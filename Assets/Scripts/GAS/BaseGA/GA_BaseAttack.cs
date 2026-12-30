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
public class GA_BaseAttack : GameAbility, IWeaponAttackInterface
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
    private Controller 控制器;
    private SearchingTarget SearchingTarget;


    /* ---- 重写父项函数 ---- */
    public override void OnGranted()
    {
        base.OnGranted();
        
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
        
        MyStats = Owner.GetComponent<CharacterStats>();
        SearchingTarget = Owner.GetComponent<SearchingTarget>();
        控制器 = Owner.GetComponent<Controller>();
    }

    public sealed override bool CanActivate()  
    {
        if (!base.CanActivate()) return false;
        return CanShoot();
    }
    
    public override void Activate()
    {
        控制器.MyTarget = SearchingTarget.ScanWithWeapon(this);
        if(控制器.MyTarget == null)
        {
            EndAbility();
            return;
        }


        // 定时器有效则证明还在转 CD
        if (ShootDelayHandle.IsValid()) return;
        if (BurstDelayHandle.IsValid()) return;

        if(ShootDelayHandle.IsValid() || BurstDelayHandle.IsValid())
        {
            控制器.动画控制器.SetBool("AttackStartCD", true);
            return;
        }
        else
        {
            控制器.动画控制器.SetBool("AttackStartCD", false);
        }
        
        // 定时器无效则说明可以开火
        TryShoot();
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
        
        CharacterStats Target = SearchingTarget.ScanWithWeapon(this);
        
        if(!Target) goto EndAbility;

        if (!CanShoot())
        {
            // 应该换弹了，但是不在这里触发，在外部 AI 部分
            // 普攻换弹已取消。
            goto EndAbility;
        }
        
        BurstCount++;

        Shoot(Target, BurstCount < MaxBurstCount);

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
        
        EndAbility: EndAbility();
    }

    // 最终射击代码
    protected virtual void Shoot(CharacterStats Target, bool IsBurst)
    {
        // 伤害、特效、动画 啥的
        AnimatorEventData AnimatorData;
        AnimatorData.AnimatorTime = GetFireDelay(IsBurst);
        
        MyStats.AnimatorEvent?.TriggerAction(TDGameTags.AnimatorFireEvent, AnimatorData);

        float AttackEnd播放倍率 = 1f;

        /*if (AttackEndHandle.IsValid())
        {
            AttackEndHandle.RemoveTimer();
        }
        AttackEndHandle = TimeManager.AddTimer(控制器.AttackEnd.length * AttackEnd播放倍率 + 2f, false, false, AimDown);
        */
        Target.DecreaseHealth(MyStats.BaseDamage.GetCurrentDamage(Target.ArmorKind), false);
    }


    void AimDown()
    {
        控制器.动画控制器.SetTrigger("AttackEnd");
    }
}