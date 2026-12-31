using TDGameLibrary;
using UnityEngine;




[CreateAssetMenu(fileName = "测试被动技能2", menuName = "Scriptable GAS/测试被动技能2")]
public class GA_Test_PSkill2 : GameAbility, IWeaponAttackInterface
{
    private CharacterStats MyStats;
    private FTimerHandle CDHandle;

    public float Damage;
    public float Range;
    public float CD;


    public float GetShootRange() => Range;
    public float GetDetectRange() => Range;


    private CharacterStats MyTarget;
    private SearchingTarget SearchingTarget;


    public override void OnGranted()
    {
        base.OnGranted();
        if(!Owner) return;

        CancelTags.AddTag(TDGameTags.IsMove);
        CancelTags.AddTag(TDGameTags.IsStun);
        CancelTags.AddTag(TDGameTags.IsDead);
        CancelTags.AddTag(TDGameTags.IsUsingSkill);

        BlockedByTags.AddTag(TDGameTags.IsMove);
        BlockedByTags.AddTag(TDGameTags.IsStun);
        BlockedByTags.AddTag(TDGameTags.IsDead);
        BlockedByTags.AddTag(TDGameTags.IsUsingSkill);
        BlockedByTags.AddTag(TDGameTags.IsUsingPSkill);

        MyStats = Owner.GetComponent<CharacterStats>();
        SearchingTarget = Owner.GetComponent<SearchingTarget>();
    }

    public sealed override bool CanActivate()
    {
        if(!base.CanActivate()) return false;
        if(CDHandle.IsValid()) return false;
        return CanUse();
    }


    bool CanUse()
    {
        return true;
    }

    public override void Activate(GeneralDataContainer ActiveData)
    {
        base.Activate(ActiveData);
        TryFireRocket();
    }

    public override void EndAbility()
    {
        base.EndAbility();
        CDHandle.RemoveTimer();
    }

    public override void OnRemoveAbility()
    {
        base.OnRemoveAbility();

        CD = default;
        MyStats = null;
    }

    private void TryFireRocket()
    {
        if(!IsActive) goto EndAbility;

        MyTarget = SearchingTarget.ScanWithWeapon(this);

        if(!MyTarget) goto EndAbility;

        //之后加生成一个挂载信息的导弹 让导弹带着伤害来源和决定啥时候造成伤害
        Shoot(MyTarget);

        CDHandle = LongTimeManager.AddTimer(CD, false, false, () =>
        {
            CDHandle = default;
            TryFireRocket();
        });

        return;

        EndAbility : EndAbility();
    }

    private void Shoot(CharacterStats Target)
    {
        Target.DecreaseHealth(Damage, true);
        //自携动画
    }

}
