shader_type spatial;
render_mode cull_back, diffuse_burley;
uniform sampler2D grass_map : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D meadow_map : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D earth_map : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D rock_map : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D gravel_map : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D verge_map : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D scree_map : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D litter_map : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D sand_map : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
// World.Cover(): how far under a tree's crown each point of the ground lies, 1 at the trunk, over cover_rect's (x, z, width, depth).
uniform sampler2D cover_map : hint_default_black, filter_linear, repeat_disable;
uniform vec4 cover_rect = vec4(0.0,0.0,1.0,1.0);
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
const vec3 GRASS=vec3(.102,.216,.019),MEADOW=vec3(.364,.302,.049),EARTH=vec3(.281,.209,.153),ROCK=vec3(.165,.14,.111),GRAVEL=vec3(.136,.119,.094),VERGE=vec3(.253,.227,.084),SCREE=vec3(.21,.134,.083),LITTER=vec3(.178,.064,.021),SAND=vec3(.519,.414,.335);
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
    // The paint's edge wanders a hand's width either way and is cut sharp; beside it lies a verge of trodden turf thinned to tufts over
    // bare soil, a painting of its own.
    float mid=noise(p*.75+19.0);
    float edge=path+4.0*path*(1.0-path)*((mid-.5)*.5+(fine-.5)*.4);
    float worn=smoothstep(.44,.56,edge);
    float verge=smoothstep(.1,.46,edge)*(1.0-worn);
    // UV is how much of a cliff the ground is here and the most of one beside it (World.Ground()): between them the distance from a
    // cliff's face over its first two cells, 0 on it and 2 clear of it. A vertex's normal cannot say, since a cliff's top and bottom
    // vertices lie on level ground: going by it, the turf hung down the face in teeth along the cells' diagonals.
    float reach=2.0-UV.x-UV.y;
    float slope=1.0-n.y;
    float crag=1.0-smoothstep(.1,.45,reach+(fine-.5)*.45+(mid-.5)*.25);
    // COLOR.a is 0 on a sea cape (World.Cape()): bare bedded rock from a gentle slope up and wherever the sea washes, shaded in facets
    // like the crags, dark along the tide line, with windblown turf only on its ledges and top.
    float cape=smoothstep(.01,.09,1.0-COLOR.a+(mid-.5)*.04);
    float rocky=max(max(smoothstep(.22-.15*cape,.5-.3*cape,slope+(drift-.5)*.12),crag),cape*(1.0-smoothstep(1.2,3.2,world.y+(mid-.5)*1.6)))*rocks;
    // Scree, a painting of its own, lies along a cliff's foot (COLOR.r, World.Ground()) and a rim of bare soil along its brow, with
    // rough turf beyond either.
    float skirt=(1.0-smoothstep(.4,1.0,reach+(mid-.5)*.7+(fine-.5)*.3))*rocks,scree=skirt*smoothstep(.3,.7,COLOR.r);
    float rough=(1.0-smoothstep(.8,1.8,reach+(mid-.5)*.8))*rocks;
    // Drier, rougher turf lies in drifts, more of it on the slopes, and along the paths.
    float dry=max(max(max(smoothstep(.5,.75,drift+slope*.6),verge*.5),rough*.75),cape*.6);
    // Bare soil shows through where the ground steepens, before the rock.
    // Under a tree's crown needles and leaf litter lie over the turf, and bare earth round its roots.
    float cover=textureLod(cover_map,(p-cover_rect.xy)/cover_rect.zw,0.0).r;
    // COLOR.b is 0 in the woods nobody walks (World.Forest()): their floor is litter close to and, from further off, the green of the
    // crowns over it, the cedar stands darker than the broadleaf between them (World.Stands()'s own waves).
    float forest=smoothstep(.3,.7,1.0-COLOR.b+(mid-.5)*.3);
    float wood=max(smoothstep(.1,.55,cover+(mid-.5)*.35+(fine-.5)*.2+(drift-.5)*.3)*.85,forest*.9);
    float soil=max(max(smoothstep(.14,.26,slope+(fine-.5)*.1)*.5,(skirt-scree)*.8),smoothstep(.86,1.0,cover+(fine-.5)*.2)*.7);
    // COLOR.g is 0 on the beach (World.Ground()), where sand lies in place of turf.
    float sand=smoothstep(.25,.75,1.0-COLOR.g+(mid-.5)*.5);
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
        // Clover and daisies speckle the lawn in drifts, seen close to.
        float patch=smoothstep(.55,.8,noise(p*.07+41.0))*(1.0-smoothstep(12.0,28.0,length(VERTEX)))*(1.0-wood)*(1.0-dry);
        if(patch>0.0){
            vec2 g=p*7.0,id=floor(g);
            float bloom=(1.0-smoothstep(.1,.17,length(fract(g)-vec2(hash(id+3.1),hash(id+7.7))*.6-.2)))*step(1.0-.22*patch,hash(id+1.7));
            turf=mix(turf,hash(id)>.45?vec3(.72,.71,.64):vec3(.7,.56,.1),bloom);
        }
        if(wood>0.0)turf=mix(turf,lay(litter_map,p*.3,dx*.3,dy*.3,far,LITTER,vec3(.125,.098,.058),1.3),wood);
        if(forest>0.0){
            float stand=smoothstep(-.2,.2,sin(p.x*.045+1.3)*sin(p.y*.05)+.5*sin(p.x*.11-p.y*.09)+.3*sin(p.x*.023+p.y*.031));
            turf=mix(turf,mix(vec3(.04,.085,.022),vec3(.02,.048,.016),stand)*(.7+.6*drift)*(.8+.4*fine),forest*smoothstep(.2,.9,far));
        }
    }
    // The road is packed earth, pebbly in drifts.
    if(under&&(worn>0.0||soil>0.0)||wet>0.0){
        earth=lay(earth_map,p*.3,dx*.3,dy*.3,far,EARTH,vec3(.332,.238,.138),2.5);
        float pebbly=smoothstep(.5,.8,noise(p*.3+11.0)*.6+fine*.4)*.6;
        if(pebbly>0.0)earth=mix(earth,lay(gravel_map,p*.45,dx*.45,dy*.45,far,GRAVEL,vec3(.25,.2,.14),1.0),pebbly);
    }
    ALBEDO=turf;
    if(under){
        ALBEDO=mix(turf,earth*vec3(.62,.56,.5),soil);
        if(verge>0.0)ALBEDO=mix(ALBEDO,lay(verge_map,p*.3,dx*.3,dy*.3,far,VERGE,vec3(.17,.16,.06),1.8),verge);
        if(scree>0.0)ALBEDO=mix(ALBEDO,lay(scree_map,p*.3,dx*.3,dy*.3,far,SCREE,vec3(.18,.15,.115),1.8),scree*.95);
        if(sand>0.0)ALBEDO=mix(ALBEDO,lay(sand_map,p*.3,dx*.3,dy*.3,far,SAND,vec3(.4,.35,.27),1.6),sand);
        ALBEDO=mix(ALBEDO,earth*mix(vec3(.78,.75,.72),vec3(1.0),smoothstep(.5,1.0,path))*mix(.88,1.06,drift),worn);
    }
    // Rock is projected from whichever side faces it, so cliffs and gorge walls are not streaked by a top-down projection; on a cliff
    // that side is mostly the triangle's own, since its top and bottom vertices' normals still point up. Its tone is cooler and darker
    // than the road's, which in sunlight it otherwise matched.
    if(rocky>0.0){
        vec3 face=normalize(cross(wx,wy));if(face.y<0.0)face=-face;
        vec3 w=pow(abs(mix(n,face,UV.x*.7)),vec3(4.0));w/=w.x+w.y+w.z;vec3 tone=vec3(.165,.155,.14);
        vec3 stone=lay(rock_map,world.xz*.17,wx.xz*.17,wy.xz*.17,far,ROCK,tone,2.4)*w.y+lay(rock_map,world.xy*.17,wx.xy*.17,wy.xy*.17,far,ROCK,tone,2.4)*w.z
            +lay(rock_map,world.zy*.17,wx.zy*.17,wy.zy*.17,far,ROCK,tone,2.4)*w.x;
        // Beds of lighter and darker stone run level through it, damp streaks down it, and moss grows where it leans back.
        stone*=mix(.7,1.18,smoothstep(.3,.7,noise(vec2(dot(p,vec2(.05,.035)),world.y*1.7+noise(p*.06)*4.0))))*mix(.82,1.0,smoothstep(.25,.6,noise(vec2(dot(p,vec2(.9,.7)),world.y*.1))));
        stone=mix(stone,vec3(.05,.075,.028)*(.6+.8*fine),smoothstep(.5,.8,face.y*.7+noise(p*.31+5.0)*.5+fine*.15-.1)*.75*(1.0-cape*.8));
        stone*=mix(1.0,1.22*mix(.6,1.0,smoothstep(-.2,.8,world.y+(mid-.5)*.4)),cape);
        ALBEDO=mix(ALBEDO,stone,rocky*mix(.92,1.0,cape));
    }
    if(wet>0.0){
        vec3 gravel=mix(earth*vec3(.42,.4,.36),textureGrad(gravel_map,p*.55,dx*.55,dy*.55).rgb*vec3(.62,.62,.6),.3+.6*smoothstep(.45,.95,wet));
        ALBEDO=mix(ALBEDO,mix(ALBEDO*vec3(.56,.58,.6),gravel,smoothstep(.2,.8,COLOR.g)),smoothstep(0.0,.55,wet));
    }
    ROUGHNESS=mix(.95,.45,wet*wet);
    // Relief without normal maps on the rock, the scree and the road: the painted ground's own light and dark read as height, and its
    // screen-space slope tilts the normal (Mikkelsen's bump mapping of unparametrized surfaces). The turf has none, which only speckled
    // it, and it fades with distance, where it would shimmer.
    if(cape*rocky>0.0){
        vec3 facet=normalize(cross(dFdx(VERTEX),dFdy(VERTEX)));if(dot(facet,NORMAL)<0.0)facet=-facet;
        NORMAL=normalize(mix(NORMAL,facet,cape*rocky*.6));
    }
    float relief=max(rocky*.05,max(worn*.03,scree*.05))*(1.0-smoothstep(.1,.5,far));
    if(relief>0.0){
        float height=dot(ALBEDO,vec3(.3,.5,.2))*relief;
        vec3 sx=dFdx(VERTEX),sy=dFdy(VERTEX),up=normalize(NORMAL),r1=cross(sy,up),r2=cross(up,sx);
        float det=dot(sx,r1);
        NORMAL=normalize(abs(det)*up-sign(det)*(dFdx(height)*r1+dFdy(height)*r2));
    }
}
