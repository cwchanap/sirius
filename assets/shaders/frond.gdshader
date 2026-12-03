shader_type spatial;
render_mode cull_disabled, diffuse_burley;
// A painted fern frond on a bent strip. COLOR.rgb tints it, darker at the crown, and COLOR.a is its sway weight, as the grass's.
uniform sampler2D frond : source_color, filter_linear_mipmap_anisotropic, repeat_disable;
void vertex(){
    vec3 w=(MODEL_MATRIX*vec4(VERTEX,1.0)).xyz;
    float gust=sin(TIME*1.6+w.x*.35+w.z*.22)*.7+sin(TIME*3.1+w.x*1.7-w.z*1.1)*.3;
    VERTEX.xz+=COLOR.a*COLOR.a*vec2(.07*gust+.03,.04*cos(TIME*1.2+w.z*.4));
}
void fragment(){
    if(!FRONT_FACING)NORMAL=-NORMAL;
    vec4 t=texture(frond,UV);
    ALBEDO=t.rgb*COLOR.rgb; ALPHA=t.a; ALPHA_SCISSOR_THRESHOLD=.45; ROUGHNESS=.85; BACKLIGHT=ALBEDO*.5;
}
