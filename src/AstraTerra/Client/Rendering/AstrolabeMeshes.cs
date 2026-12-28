using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace AstraTerra.Client.Rendering;

/// <summary>
/// Draws an astrolabe with the plate it is carrying, or a plate on its own: bare metal until it is cut,
/// then engraved for that latitude.
/// </summary>
/// <remarks>
/// The plate belongs to the itemstack and the game hands an item one model, so a cut one is
/// drawn from here. Each shape carries the blank plate, which means a new one needs nothing from this
/// class. Engravings are a handful of textures rather than one per latitude: at the size the
/// plate is seen, neighbouring ones cannot be told apart, and the exact lines are on the dial.
/// </remarks>
public sealed class AstrolabeMeshes : IDisposable
{
    /// <summary>The spacing of the engravings `tools/build_astrolabe_shape.py` draws.</summary>
    public const int EngravingStepDeg = 15;

    /// <summary>The texture code the shape gives its plate, and nothing else.</summary>
    public const string PlateTexture = "plate";

    private readonly ICoreClientAPI api;
    private readonly Dictionary<string, MultiTextureMeshRef> meshes = [];

    /// <summary>Chunk meshes are built on worker threads, and the shape they are built from is shared.</summary>
    private readonly object gate = new();
    private readonly Dictionary<string, Shape> shapes = [];

    private AstrolabeMeshes(ICoreClientAPI api)
    {
        this.api = api;
    }

    public static AstrolabeMeshes? Active { get; private set; }

    public static void Install(ICoreClientAPI api)
    {
        Reset();
        Active = new AstrolabeMeshes(api);
    }

    public static void Reset()
    {
        Active?.Dispose();
        Active = null;
    }

    /// <summary>
    /// The texture code of the engraving nearest a plate's latitude, or nothing for a blank plate.
    /// </summary>
    /// <remarks>
    /// Hemisphere is dropped because a southern plate is laid out from its own pole: the circles are
    /// the same and only the letters on the rim differ.
    /// </remarks>
    public static string? Engraving(double? plateLatitudeDeg)
    {
        if (plateLatitudeDeg is not { } latitude || !double.IsFinite(latitude))
        {
            return null;
        }

        var nearest = (int)Math.Round(
            Math.Min(Math.Abs(latitude), 90.0) / EngravingStepDeg,
            MidpointRounding.AwayFromZero) * EngravingStepDeg;
        return $"{PlateTexture}-{nearest}";
    }

    public static string CacheKey(Item item, double? plateLatitudeDeg)
        => $"{item.Code}|{Engraving(plateLatitudeDeg) ?? "blank"}";

    /// <summary>The model for a cut plate, or nothing when the item's own model is the right one.</summary>
    public MultiTextureMeshRef? Get(Item item, double? plateLatitudeDeg)
    {
        if (Engraving(plateLatitudeDeg) is not { } engraving)
        {
            return null;
        }

        var key = CacheKey(item, plateLatitudeDeg);
        if (meshes.TryGetValue(key, out var cached) && !cached.Disposed)
        {
            return cached;
        }

        // Uploading is an OpenGL call, and OpenGL belongs to the main thread.
        if (Environment.CurrentManagedThreadId != RuntimeEnv.MainThreadId)
        {
            return null;
        }

        MeshData? mesh;
        lock (gate)
        {
            if (EngravedShape(item, engraving) is not { } shape)
            {
                return null;
            }

            api.Tesselator.TesselateShape(item, shape, out mesh);
        }

        if (mesh is null)
        {
            return null;
        }

        return meshes[key] = api.Render.UploadMultiTextureMesh(mesh);
    }

    /// <summary>The same model for a shelf or a display case, which draws it into its own chunk.</summary>
    public MeshData? BuildDisplayMesh(Item item, double? plateLatitudeDeg, ITextureAtlasAPI targetAtlas)
    {
        if (Engraving(plateLatitudeDeg) is not { } engraving)
        {
            return null;
        }

        lock (gate)
        {
            if (EngravedShape(item, engraving) is not { } shape)
            {
                return null;
            }

            var textures = new Dictionary<string, AssetLocation>(shape.Textures);
            foreach (var (code, texture) in item.Textures)
            {
                textures[code] = texture.Baked?.BakedName ?? texture.Base;
            }

            var source = new ContainedTextureSource(api, targetAtlas, textures, $"Astrolabe plate on {item.Code}");
            api.Tesselator.TesselateShape("astraterra:astrolabe", shape, out MeshData? mesh, source, null);
            return mesh;
        }
    }

    public void Dispose()
    {
        foreach (var mesh in meshes.Values)
        {
            if (!mesh.Disposed)
            {
                mesh.Dispose();
            }
        }

        meshes.Clear();
        shapes.Clear();
    }

    private Shape? EngravedShape(Item item, string engraving)
    {
        var path = item.Shape.Base.Clone().WithPathPrefixOnce("shapes/").WithPathAppendixOnce(".json");
        if (!shapes.TryGetValue(path, out var baseShape))
        {
            if (Shape.TryGet(api, path) is not { } loaded)
            {
                api.Logger.Warning("AstraTerra could not load {0}; its plate will look blank.", path);
                return null;
            }

            baseShape = shapes[path] = loaded;
        }

        var shape = baseShape.Clone();
        foreach (var element in shape.Elements)
        {
            // Clone() copies the array of faces but not the faces in it, so changing one in place
            // would engrave the blank plate every other one is built from.
            element.FacesResolved = element.FacesResolved?.Select(face => Engrave(face, engraving)).ToArray();
        }

        return shape;
    }

    private static ShapeElementFace? Engrave(ShapeElementFace? face, string engraving)
        => face?.Texture != PlateTexture
            ? face
            : new ShapeElementFace
            {
                Texture = engraving,
                Uv = (float[]?)face.Uv?.Clone(),
                Rotation = face.Rotation,
                Glow = face.Glow,
                Enabled = face.Enabled,
            };
}
