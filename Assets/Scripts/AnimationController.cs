// 用于动画控制

using System;
using System.Collections.Generic;
using Pathfinding;
using UnityEngine;

public class AnimationController : MonoBehaviour
{

    Animator 动画控制器;
    FollowerEntity 寻路系统;
    AbilitySystemComponent ASC;
    CharacterStats MyStats;
    Controller 控制器;
    
    [NonSerialized] public AbilityTimeManager TimeManager;

    /*
     * Animator 字符串哈希缓存
     */
    private static readonly int AttackSpeed = Animator.StringToHash("AttackSpeed");
    private static readonly int MoveSpeed = Animator.StringToHash("MoveSpeed");
    private static readonly int HasTarget = Animator.StringToHash("HasTarget");
    private static readonly int Shoot = Animator.StringToHash("Shoot");
    private static readonly int AttackEnd = Animator.StringToHash("AttackEnd");
    private static readonly int Dead = Animator.StringToHash("Dead");


    /*
     * 动画时长获取
     * 牛魔的,Unity 神了
     */
    [SerializeField] private AnimationClip Shooting;
    [SerializeField] private AnimationClip ShootDelay;
    
    private Dictionary<AnimationClip, AnimationClip> AnimationOverrides = null;
    private FTimerHandle AttackEndHandle;

    public float GetAnimationDuration(AnimationClip OriginalClip)
    {
        if (OriginalClip == null)
            return 0f;

        if (AnimationOverrides == null)
        {
            AnimationOverrides = new();

            if (动画控制器.runtimeAnimatorController
                is AnimatorOverrideController overrideController)
            {
                var overrides =
                    new List<KeyValuePair<AnimationClip, AnimationClip>>();

                overrideController.GetOverrides(overrides);

                foreach (var pair in overrides)
                {
                    AnimationOverrides[pair.Key] = pair.Value;
                }
            }
        }

        if (AnimationOverrides.TryGetValue(OriginalClip, out var overrideClip)
            && overrideClip != null)
        {
            return overrideClip.length;
        }

        return OriginalClip.length;
    }


    void Awake()
    {
        动画控制器 = GetComponent<Animator>();
        寻路系统 = GetComponentInParent<FollowerEntity>();
        ASC = GetComponent<AbilitySystemComponent>();
        MyStats = GetComponent<CharacterStats>();
        控制器 = GetComponent<Controller>();

        动画控制器.CrossFade("Idle", 0.1f, 0);

        MyStats.Death += Death;

        MyStats.AnimatorEvent += (TDGameTags.AnimatorFireEvent, ShootAnim);
        MyStats.AnimatorEvent += (TDGameTags.AnimatorRevivedEvent, RevivedAnim);

        TimeManager = new();
    }
    
    void OnDestroy()
    {
        TimeManager?.ClearAll();
    }

    void Update()
    {
        动画控制器.SetFloat(MoveSpeed, 寻路系统.velocity.magnitude);
        动画控制器.SetBool(HasTarget, 控制器.MyTarget);
    }

    void ShootAnim(AnimatorEventData AnimData)
    {
        动画控制器.SetTrigger(Shoot);
        //Debug.Log(AnimData.AnimatorTime / GetAnimationDuration(ShootClip));
        
        float AttackDuration = GetAnimationDuration(Shooting) + GetAnimationDuration(ShootDelay);
        动画控制器.SetFloat(AttackSpeed, 
            AttackDuration / AnimData.AnimatorTime);

        if (AttackEndHandle.IsValid()) AttackEndHandle.RemoveTimer();
        AttackEndHandle = TimeManager.AddTimer(AttackDuration + 2f, false, false, AimDown);
    }

    void AimDown()
    {
        动画控制器.SetTrigger(AttackEnd);
    }




    void Death()
    {
        动画控制器.SetTrigger(Dead);
    }

    void RevivedAnim(AnimatorEventData AnimData)
    {
        动画控制器.CrossFade("Idle", 0.1f, 0);
    }


    //=====================================================

    [SerializeField] private GameObject 开火特效;
    [SerializeField] private Transform 开火特效位置;




    public void 生成枪口火焰()
    {
        Instantiate(开火特效, 开火特效位置.position, 开火特效位置.rotation);
    }
}
