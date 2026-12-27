#version 330 core
layout(location = 0) in vec3 vertexPositionIn;
uniform mat4 projectionMatrix;
uniform mat4 viewMatrix;
uniform mat4 modelMatrix;
uniform vec4 body;
uniform vec3 rightAxis;
uniform vec3 upAxis;
uniform vec3 pole;
uniform int ringPass;
uniform vec2 scopeScale;

out vec3 sight;
out vec2 scopePosition;
flat out vec3 east;
flat out vec3 meridian;

void main() {
    vec3 toward = -normalize(body.xyz);
    vec2 tilt = vec2(dot(pole, rightAxis), dot(pole, upAxis));
    tilt = dot(tilt,tilt) > 1e-10 ? normalize(tilt) : vec2(0,1);
    east = tilt.y * rightAxis - tilt.x * upAxis;
    vec3 north = tilt.x * rightAxis + tilt.y * upAxis;
    meridian = normalize(dot(pole,north) * toward - dot(pole,toward) * north);
    vec3 offset = ringPass != 0
        ? east * vertexPositionIn.x + meridian * vertexPositionIn.y
        : rightAxis * vertexPositionIn.x + upAxis * vertexPositionIn.y;
    sight = normalize(body.xyz + body.w * offset);
    gl_Position = projectionMatrix * viewMatrix * modelMatrix * vec4(39.5 * sight, 1.0);
    scopePosition = gl_Position.xy * scopeScale;
}
