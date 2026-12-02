shader_type spatial;
render_mode cull_back, diffuse_burley;
uniform sampler2D grass_map : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D meadow_map : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D earth_map : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D rock_map : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D gravel_map : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
// The paddies' aze are earth banks however steep, so their material turns the slope's rock off.
uniform float rocks = 1.0;
varying vec3 world;
varying vec3 terrain_normal;
void vertex() { world=(MODEL_MATRIX*vec4(VERTEX,1.0)).xyz; terrain_normal=MODEL_NORMAL_MATRIX*NORMAL; }
float hash(vec2 p){ return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453); }
float noise(vec2 p){
    vec2 i=floor(p),f=fract(p); f=f*f*(3.0-2.0*f);
    return mix(mix(hash(i),hash(i+vec2(1,0)),f.x),mix(hash(i+vec2(0,1)),hash(i+vec2(1,1)),f.x),f.y);
}
// Each texture is laid twice, the second six times larger and turned, so neither's repeat shows. Close to, the large one is blurred
// and only drifts the colour; far off, where the small one has blurred to its mean, it is the ground's detail.
// The painting's own mean colour is traded for `tone`, and its brushwork about that mean deepened `depth` times.
const mat2 TURN=mat2(vec2(.8,.6),vec2(-.6,.8));
vec3 lay(sampler2D map,vec2 uv,vec2 dx,vec2 dy,float far,vec3 mean,vec3 tone,float depth) {
    float blur=exp2(4.5*(1.0-far));
    vec3 near=textureGrad(map,uv,dx,dy).rgb,wide=textureGrad(map,TURN*uv*.17+vec2(.37,.61),TURN*dx*.17*blur,TURN*dy*.17*blur).rgb;
    return tone*max(mix(vec3(1.0),mix(near,wide,mix(.35,.8,far))/mean,depth),.15);
}
const vec3 GRASS=vec3(.102,.216,.019),MEADOW=vec3(.364,.302,.049),EARTH=vec3(.281,.209,.153),ROCK=vec3(.165,.14,.111),GRAVEL=vec3(.136,.119,.094);
void fragment() {
    vec2 p=world.xz;
    vec2 dx=dFdx(p),dy=dFdy(p);
    vec3 wx=dFdx(world),wy=dFdy(world);
    vec3 n=normalize(terrain_normal);
    float far=smoothstep(10.0,60.0,length(VERTEX));
    float drift=noise(p*.045)*.65+noise(p*.13+7.3)*.35,fine=noise(p*1.9)*.65+noise(p*6.3)*.35;
    // UV2.y is World.RoadGap(), or a footpath's World.PathGap(): the road's paint runs out from 2 to 3.3 m off its middle.
    float path=1.0-smoothstep(2.0,3.3,UV2.y);
    float plaza=(1.0-smoothstep(7.0,11.0,length(p-vec2(0.0,21.0))));
    plaza=max(plaza,1.0-smoothstep(5.0,8.0,length(p-vec2(-2.0,-255.0))));
    path=max(path,plaza);
    // The paint's edge is broken up where it fades, and the grass beside it is trodden dry.
    float worn=smoothstep(.4,.6,path+4.0*path*(1.0-path)*(fine-.5)*.7);
    // A vertex's normal is the ground's own at that point, so across a cliff's top cell it runs from level to sheer and the turf hung down
    // the face in teeth along the cells' diagonals. A steep triangle is rock all over: its own normal counts once it is steep.
    vec3 face=normalize(cross(wx,wy));if(face.y<0.0)face=-face;
    float slope=1.0-n.y,steep=1.0-face.y,sheer=smoothstep(.2,.4,steep);
    // Drier, rougher turf lies in drifts, more of it on the slopes, and along the paths.
    float dry=max(smoothstep(.5,.75,drift+slope*.6),smoothstep(.05,.5,path)*.55);
    // Bare soil shows through where the ground steepens, before the rock.
    float soil=smoothstep(.14,.26,slope+(fine-.5)*.1)*.5;
    float rocky=smoothstep(.22,.5,max(slope,steep*sheer)+(drift-.5)*.12)*rocks;
    // UV2.x is World.Shore(), the ground's height above the waterline: wet earth from .35 m down, then gravel by the water.
    float wet=1.0-smoothstep(.05,.35,UV2.x);
    // A texture is read only where it shows: open lawn takes the grass's two samples alone, and under whole rock, which lets 8% of
    // the ground through, that ground is the grass's flat tone.
    vec3 turf=vec3(.093,.156,.034),earth=vec3(0.0);
    bool under=rocky<1.0;
    if(under&&worn<1.0){
        turf=lay(grass_map,p*.3,dx*.3,dy*.3,far,GRASS,turf,2.2);
        if(dry>0.0)turf=mix(turf,lay(meadow_map,p*.27,dx*.27,dy*.27,far,MEADOW,vec3(.202,.195,.054),1.5),dry);
        turf*=mix(vec3(.84,.9,.86),vec3(1.12,1.07,.94),noise(p*.021+3.1));
    }
    // The road is packed earth, pebbly in drifts.
    if(under&&(worn>0.0||soil>0.0)||wet>0.0){
        earth=lay(earth_map,p*.3,dx*.3,dy*.3,far,EARTH,vec3(.332,.238,.138),2.5);
        float pebbly=smoothstep(.5,.8,noise(p*.3+11.0)*.6+fine*.4)*.6;
        if(pebbly>0.0)earth=mix(earth,lay(gravel_map,p*.45,dx*.45,dy*.45,far,GRAVEL,vec3(.25,.2,.14),1.0),pebbly);
    }
    ALBEDO=turf;
    if(under)ALBEDO=mix(mix(turf,earth*vec3(.62,.56,.5),soil),earth*mix(vec3(.78,.75,.72),vec3(1.0),smoothstep(.5,1.0,path))*mix(.88,1.06,drift),worn);
    // Rock is projected from whichever side faces it, so cliffs and gorge walls are not streaked by a top-down projection; on a sheer
    // triangle that side is mostly the triangle's own, since its top and bottom vertices' normals still point up. Its tone is cooler
    // and darker than the road's, which in sunlight it otherwise matched.
    if(rocky>0.0){
        vec3 w=pow(abs(mix(n,face,sheer*.7)),vec3(4.0));w/=w.x+w.y+w.z;vec3 tone=vec3(.165,.155,.14);
        vec3 stone=lay(rock_map,world.xz*.17,wx.xz*.17,wy.xz*.17,far,ROCK,tone,2.4)*w.y+lay(rock_map,world.xy*.17,wx.xy*.17,wy.xy*.17,far,ROCK,tone,2.4)*w.z
            +lay(rock_map,world.zy*.17,wx.zy*.17,wy.zy*.17,far,ROCK,tone,2.4)*w.x;
        ALBEDO=mix(ALBEDO,stone,rocky*.92);
    }
    if(wet>0.0){
        vec3 gravel=mix(earth*vec3(.42,.4,.36),textureGrad(gravel_map,p*.55,dx*.55,dy*.55).rgb*vec3(.62,.62,.6),.3+.6*smoothstep(.45,.95,wet));
        ALBEDO=mix(ALBEDO,gravel,smoothstep(0.0,.55,wet));
    }
    ROUGHNESS=mix(.95,.45,wet*wet);
}
