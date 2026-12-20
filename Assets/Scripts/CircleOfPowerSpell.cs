public sealed partial class TrainingGame
{
    const string PowerCircleTitle="原力法阵";
    // Area saves resolve as one batch. Concentration is reconciled after damage,
    // so an earlier target dropping to 0 HP cannot undo another target's save.
    bool PowerBenefits(int actor)=>concentrationSpell==PowerCircleTitle&&worldRounds<concentrationExpiresWorld&&
        HidingAllies(0,actor)&&LaughterAlive(actor)&&InHolyRange(actor);

    void CastPowerCircle()
    {
        concentrationSpell=PowerCircleTitle;
        concentrationExpiresRound=int.MaxValue;
        concentrationExpiresWorld=worldRounds+100;
        history.Insert(0,"原力法阵 · 30尺内自己和盟友对抗法术及魔法效果的豁免具有优势，豁免成功原应减半的伤害降为0。");
    }
}
