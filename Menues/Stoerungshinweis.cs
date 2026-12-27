using UnityEngine;using static Aschflut.Druck;
namespace Aschflut {public partial class Ablauf {
 // Knopf zum Mitarbeiten an jeder Störung in Reichweite. Wegstämme haben ihren eigenen Hinweis.
 void StoerungsHinweis(){
  var f=fahrt;if(f==null||f.Folgen==null)return;var x=f.StoerungHier();if(x==null)return;
  Lage(f.StoerungTitel(x)+(x.arbeit>0&&x.arbeit<9999?" · "+Mathf.FloorToInt(x.geleistet)+" / "+Mathf.CeilToInt(x.arbeit)+" s":""));if(f.StoerungAbwarten(x))return;
  if(x.material!=""&&!x.materialDa)Lage("Nötig: "+x.materialMenge+" × "+x.material);
  if(Handlung("Mit anpacken",f.k.gefahr<=0))f.StoerungArbeitStart(x.id);
 }
}}
