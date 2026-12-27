#ifndef ASCHFLUT_DUNST
#define ASCHFLUT_DUNST
// Gemeinsamer Dunst der offenen Welt (Glockenbruch). Farben und Stärke kommen je Tagesphase aus
// Buehne/Tageslicht.cs. Bei Tag ergeben sich genau die früher in jedem Shader fest eingetragenen Werte.
float3 _DunstNah;    // Dunstfarbe im Nahbereich, geht bis 130 m in _FogWater über
float4 _DunstSonne;  // rgb Schein um Sonne oder Mond, w Stärke des Talnebels (1 = Tag)
float BruchLuft(float d,float hoehe,float gewitter){
   float h=(1.-smoothstep(1.,21.,hoehe))*_DunstSonne.w;
   float farD=max(0.,d-6.);
   return 1.-exp2(-farD*(.0051+.0102*(.275*h+.23*gewitter)+.000022*farD));
}
float3 BruchSchleier(float3 fern,float3 L,float3 V,float d,float gewitter){
   float3 mist=lerp(_DunstNah,fern,smoothstep(22.,130.,d));
   return mist+_DunstSonne.rgb*pow(saturate(dot(L,-V)),7.)*(1.-gewitter*.9);
}
#endif
