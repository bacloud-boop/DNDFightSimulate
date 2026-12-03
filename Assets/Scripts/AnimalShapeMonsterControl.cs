using System.Collections;

public sealed partial class TrainingGame
{
    IEnumerator TryMonsterAnimalExit()
    {
        if(!monsterActions.ShouldExitAnimalForm(AnimalShapeVisible(-1),combat.MonsterCanAct,combat.MonsterBonusActionAvailable,true))yield break;
        PreparedAnimalShape prepared;string error;
        if(!TryPrepareAnimalRevert(-1,null,out prepared,out error))yield break;
        yield return UseAnimalRevert(-1,prepared,combat.TryUseMonsterBonusAction);
    }
}
