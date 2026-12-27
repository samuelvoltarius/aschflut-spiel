using System;
namespace Aschflut {public partial class Fahrt {
 static string NetzRolleAnzeige(string r)=>Netzklassen.Name(r);
 static string NetzHerkunftAnzeige(int h)=>h==1?"Aschenvolk":h==2?"Gezeitenvolk":h==3?"Glockenhirten":"Herkunft unbekannt";
 static int NetzWaffenIndex(string w)=>w=="stab"?0:w=="bogen"?1:w=="klinge"?2:3;
 static int NetzSlotCode(string id,int slot){if(slot<0||slot>=3||string.IsNullOrEmpty(id))return 0;string suffix="."+slot;if(!id.EndsWith(suffix,StringComparison.Ordinal))return 0;string serie=id.Substring(0,id.Length-suffix.Length);int i=serie=="glut"?0:serie=="nebel"?1:serie=="hirsch"?2:-1;return i<0?0:1+i*3+slot;}
 static string NetzSatzId(NetzFigur n,int i)=>n.satz!=null&&n.satz.Length==3?n.satz[i]:null;
 static string NetzSatzSignatur(NetzFigur n)=>n.satz!=null&&n.satz.Length==3?string.Join("|",n.satz):"";
 void NetzAusstattung(NetzBildEintrag e,NetzFigur n){if(sammelHolt)return;var f=NetzFunde(e,n);if(f==null)return;e.ruestung?.Anlegen(f[0],f[1],f[2]);e.falkSatz?.Anlegen(f[0],f[1],f[2]);}
 Fund[] NetzFunde(NetzBildEintrag e,NetzFigur n){bool gewand=n.art=="bewohner"&&e.modell!=3;string sn=gewand?Feuerleute.Von(n)?.serie??"nebel":null;string a=gewand?sn+".0":NetzSatzId(n,0),b=gewand?sn+".1":NetzSatzId(n,1),c=gewand?sn+".2":NetzSatzId(n,2);if(e.ausruestungsSignatur!=null&&e.aus0==a&&e.aus1==b&&e.aus2==c)return null;e.aus0=a;e.aus1=b;e.aus2=c;e.ausruestungsSignatur=NetzSatzSignatur(n);var f=new Fund[3];if(gewand||n.satz!=null&&n.satz.Length==3)for(int slot=0;slot<3;slot++){int code=NetzSlotCode(slot==0?a:slot==1?b:c,slot);if(code!=0)f[slot]=new Fund{slot=slot,schmuck=code,up=0};}return f;}
}}
