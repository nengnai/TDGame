// 基础普攻

// @todo:实现伤害、特效函数

using TDGameLibrary;
using UnityEngine;

public interface IWeaponAttackInterface
{
    float GetShootRange();
    float GetDetectRange();
}

[CreateAssetMenu(fileName = "普通射击", menuName = "Scriptable GAS/NewScriptableObjectScript")]
public class GA_BaseAttack : GameAbility, IWeaponAttackInterface, IAutoTriggerInterface
{
    // 攻击间隔
    public float ShootDelay = 0.1f;
    public float BurstDelay = 0.01f;
    
    //一轮最大连发次数
    public int MaxBurstCount = 1;
    
    private FTimerHandle BurstDelayHandle;
    private FTimerHandle ShootDelayHandle;
    private FTimerHandle AttackEndHandle;
    private int BurstCount = 0;
    
    private CharacterStats MyStats;
    private CharacterStats TargetStats;

    private void OnEnable()
    {
        // 添加技能标签
        OwnTags.AddTag(TDGameTags.AbilityAttack);
        OwnTags.AddTag(TDGameTags.AbilityAutoTrigger);
        
        AddTags.AddTag(TDGameTags.IsAttack);
        
        // 禁止移动时开火
        CancelTags.AddTag(TDGameTags.IsMove);
        CancelTags.AddTag(TDGameTags.IsStun);
        CancelTags.AddTag(TDGameTags.IsDead);
        CancelTags.AddTag(TDGameTags.IsUsingSkill);
        CancelTags.AddTag(TDGameTags.IsUsingPSkill);

        BlockedByTags.AddTag(TDGameTags.IsMove);
        BlockedByTags.AddTag(TDGameTags.IsStun);
        BlockedByTags.AddTag(TDGameTags.IsDead);
        BlockedByTags.AddTag(TDGameTags.IsUsingSkill);
        BlockedByTags.AddTag(TDGameTags.IsUsingPSkill);
    }
        
        
    /* ---- 重写父项函数 ---- */
    public override void OnGranted()
    {
        base.OnGranted();
        
        MyStats = Owner.GetComponent<CharacterStats>();
    }

    public override bool CanActivate()
    {
        if (!base.CanActivate()) return false;
        return CanShoot();
    }

    public override bool CheckTargetData(GeneralDataContainer ActiveData)
    {
        if (!base.CheckTargetData(ActiveData)) return false;
        CharacterStats Target = ActiveData.Get<CharacterTargetData>(TDGameTags.AbilityTarget).Stats;
        if (!Target) return false;
        if (!Owner) return false;
        if (Vector3.Distance(Owner.transform.position, Target.transform.position) > GetShootRange()) return false;
        return true;
    }

    public override void Activate(GeneralDataContainer ActiveData)
    {
        base.Activate(ActiveData);

        UpdateAbilityData(ActiveData);
        if(!TargetStats)
        {
            EndAbility();
            return;
        }

        // 定时器有效则证明还在转 CD
        if (ShootDelayHandle.IsValid()) return;
        if (BurstDelayHandle.IsValid()) return;
        
        // 定时器无效则说明可以开火
        TryShoot();
    }

    public override void UpdateAbilityData(GeneralDataContainer ActiveData)
    {
        base.UpdateAbilityData(ActiveData);
        TargetStats = ActiveData.Get<CharacterTargetData>(TDGameTags.AbilityTarget).Stats;
    }


    /* ---- 实现接口 ---- */
    // 获取射击距离
    public float GetShootRange() => MyStats.GetModifiedValue(TDGameTags.ShootRange);
    public float GetDetectRange() => MyStats.GetModifiedValue(TDGameTags.DetectRange);
    
    // 获取射击时间
    protected float GetFireDelay(bool IsBurst = false) => IsBurst ? 
            MyStats.GetModifiedValue(TDGameTags.BurstDelay, BurstDelay) :
            MyStats.GetModifiedValue(TDGameTags.ShootDelay, ShootDelay);
    
    /* ---- 射击实现 ---- */
    // 用于计算是否可以射击
    protected virtual bool CanShoot()
    {
        return true;
    }
    
    // 射击时判断
    private void TryShoot()
    {
        if (!IsActive) goto EndAbility;
        
        if(!TargetStats) goto EndAbility;
        
        if (Vector3.Distance(Owner.transform.position, TargetStats.transform.position) > GetShootRange()) goto EndAbility;

        if (!CanShoot())
        {
            // 应该换弹了，但是不在这里触发，在外部 AI 部分
            // 普攻换弹已取消。
            goto EndAbility;
        }
        
        BurstCount++;

        Shoot(TargetStats, BurstCount < MaxBurstCount);

        if (BurstCount >= MaxBurstCount)
        {
            //Debug.LogError(GetFireDelay());
            ShootDelayHandle = LongTimeManager.AddTimer(GetFireDelay(), false, false, () => 
            {
                BurstCount = 0;
                TryShoot();
            });
        }
        else
        {
            //Debug.LogError(GetFireDelay(true));
            BurstDelayHandle = LongTimeManager.AddTimer(GetFireDelay(true), false, false, TryShoot);
        }

        return;
        
        EndAbility: Owner.EndAbility(Handle);
    }

    // 最终射击代码
    protected virtual void Shoot(CharacterStats Target, bool IsBurst)
    {
        // 伤害、特效、动画 啥的
        AnimatorEventData AnimatorData;
        AnimatorData.AnimatorTime = GetFireDelay(IsBurst);
        
        MyStats.AnimatorEvent?.TriggerAction(TDGameTags.AnimatorFireEvent, AnimatorData);
        
        Target.DecreaseHealth(MyStats.BaseDamage.GetCurrentDamage(Target.ArmorKind), false);
    }

    public void TryToAutoTrigger(Controller TC)
    {
        // 计算索敌
        var Target = TC.SearchingTarget.ScanWithWeapon(this);
            
        // 如果是普攻就给他同步过去,兼容旧代码
        if (TC.普攻 == Handle) { TC.MyTarget = Target; }

        // 构造数据
        GeneralDataContainer Data = new();
        Data.Add(TDGameTags.AbilityTarget, new CharacterTargetData(Target));

        // 调用或者更新数据
        if (IsActive) { TC.ASC.UpdateAbilityData(Handle, Data); }
        else { TC.ASC.ActivateAbility(Handle, Data); }
    }
}