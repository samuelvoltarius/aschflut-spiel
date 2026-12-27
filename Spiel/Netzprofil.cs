using System;using UnityEngine;
namespace Aschflut {public partial class Ablauf {
 void NetzProfilVorbereiten(Fahrt f){if(f==null)return;int figur=weltprobeFigur;f.s.hero=figur>=3?1:Mathf.Clamp(figur,0,2);f.s.figurenId=Reisegesicht.Id(figur);f.s.ausruestungsRolle=Ausruestungsprofile.Maske(weltprobeRolle)!=0?weltprobeRolle:null;f.s.stil=Mathf.Max(0,Ausruestungsprofile.Stil(weltprobeRolle));f.s.herkunft=-1;f.s.besitz.Clear();Array.Clear(f.s.aktiv,0,f.s.aktiv.Length);f.Werte(true);}
}}
