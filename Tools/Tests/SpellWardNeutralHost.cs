// Neutral ward host for older standalone spell checks. Actual ward checks have dedicated runners.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public sealed partial class TrainingGame
{
    IEnumerator AddMinorDamage(int actor,bool crit,long[] raw){yield break;}
    bool MinorCanHit(int actor)=>false;
    System.Collections.IEnumerator HeatedBody(int attacker,int target){yield break;}
    int StaticPenalty(int actor)=>0;
    System.Collections.IEnumerator ShowStaticPenalty(int actor,int value){yield break;}
    bool PowerBenefits(int actor)=>false;
    bool PurityBenefits(int actor)=>false;
    bool ContagionPenalty(int actor,int ability)=>false;
    bool DancePenalty(int actor)=>false;

bool Foresight(int actor)=>false;bool wardHostBlocks;void NoteFriendsSave(int source){}
#if !SANCTUARY_ORB_RUNTIME
 sealed class SanctuaryPlan {public readonly List<int> Targets;public bool Accepted;public SanctuaryPlan(int id,string scope=""){Targets=new List<int>{id};}}
 IEnumerator CheckSanctuary(int source,SanctuaryPlan plan,Func<int,int,bool> legal,bool automatic=false,bool redirect=true,bool separateAttacks=false){plan.Accepted=!wardHostBlocks;yield break;}
#endif
 IEnumerator PrepareSanctuary(int source,SanctuaryPlan plan,int range,bool sight=false,bool primary=false,bool automatic=false,bool redirect=true,Vector2Int? origin=null,int originSpaces=1,bool separateAttacks=false)=>CheckSanctuary(source,plan,(id,index)=>true,automatic,redirect);
 void NoteSanctuaryAttack(int source,int? target=null){
#if SANCTUARY_ORB_RUNTIME
 sanctuaryEffects.End(source);
#endif
 }
 bool EvilGoodAttackPenalty(int source,int target)=>false;void NoteDuelSpellTargets(IEnumerable<int> targets){}void NoteDuelSpellTarget(int target){}
}
