// The sampled lip margins are in undeformed head space with facial shapes
// applied. Match their handedness to the dental arch. The lower teeth rotate.
float4 _Mundspalt[7],_Zahnwert;
float3 Schmelz(float3 p,float2 q,float3 col,float3 n,float3 v){
    float idx=clamp(3.+p.x/.00715,0.,5.999);
    int j=(int)idx;
    float4 a=_Mundspalt[j],b=_Mundspalt[j+1];
    float2 w=saturate((p.x-a.xz)/max(.001,b.xz-a.xz));
    float2 lip=lerp(a.yw,b.yw,w);
    float h=max(.0,lip.x-lip.y);
    float low=_Zahnwert.z;
    float m=p.y-low*(sin(_Zahnwert.y)*(p.z-.016)+(1.-cos(_Zahnwert.y))*(p.y-1.692));
    float window=smoothstep(-.0038,.0036,lip.x-m)*smoothstep(-.0049,.0029,m-lip.y);
    float transmission=.108+.474*smoothstep(.00018,.0027,h)+.418*smoothstep(.00024,.0067,h);
    float vis=transmission*(.508+.722*window);
    float front=1.-smoothstep(.007,.030,abs(p.x));
    float rim=1.-smoothstep(.046,.228,min(q.y,1.-q.y));
    float contact=smoothstep(.52,.988,abs(sin(6.283185*q.x)));
    float3 enamel=lerp(float3(.965,.877,.802),float3(.852,.821,.802),rim);
    enamel*=1.-float3(.03,.07,.092)*contact;
    float diffuse=saturate(dot(col,float3(.232,.608,.16)));
    float small=.983+.031*Faser(177.*q);
    float depth=.147+.853*front;
    float3 glow=(.221+.437*diffuse)*enamel*depth*(.615+.385*saturate(dot(n,v)))*small*(1.-.176*contact);
    float3 halfv=normalize(v+normalize(float3(.26,.26,-.95)));
    glow+=float3(.141,.122,.113)*pow(saturate(dot(n,halfv)),72.)*(.22+.78*front);
    glow+=.030*enamel*depth*rim;
    return glow*vis*lerp(.281,1.,smoothstep(.01,.814,_Zahnwert.x))*lerp(1.,.51,low);
}