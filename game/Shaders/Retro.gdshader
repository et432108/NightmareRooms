shader_type canvas_item;
uniform float strength : hint_range(0.0,1.0) = 0.35;
uniform float danger : hint_range(0.0,1.0) = 0.0;
void fragment(){
 vec2 uv=UV; float vignette=smoothstep(0.35,0.78,length(uv-0.5));
 float scan=mod(FRAGCOORD.y,3.0)<1.0?0.028:0.0;
 float grain=fract(sin(dot(floor(FRAGCOORD.xy/2.0),vec2(12.9898,78.233)))*43758.5453)*0.025;
 COLOR=vec4(mix(vec3(0.01),vec3(0.18,0.01,0.005),danger),clamp((vignette*0.68+scan+grain)*strength+danger*0.15*vignette,0.0,0.7));
}
