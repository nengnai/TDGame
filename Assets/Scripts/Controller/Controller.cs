// 角色控制器主要实现

using Pathfinding;
using Unity.VisualScripting;
using UnityEngine;

public partial class Controller : MonoBehaviour
{
    [DoNotSerialize] public CharacterStats MyStats;
    [DoNotSerialize] public CharacterStats MyTarget;
    [DoNotSerialize] public AbilitySystemComponent ASC;
    [DoNotSerialize] public FollowerEntity 寻路系统;
    [DoNotSerialize] public SearchingTarget SearchingTarget;
    [DoNotSerialize] public Animator 动画控制器;
    
    
    
    public FAbilityHandle 普攻;
    GA_BaseAttack 普攻实例;
    //忘了这个干啥用的

    public FAbilityHandle 被动技能;
    
    
    private FTimerHandle UpdateTimerHandle;
    private const float 检测周期时间 = 0.1f;
    
    
    void Awake()
    {
        MyStats = GetComponent<CharacterStats>();
        SearchingTarget = GetComponent<SearchingTarget>();
        ASC = GetComponent<AbilitySystemComponent>();
        寻路系统 = GetComponentInParent<FollowerEntity>();
        动画控制器 = GetComponent<Animator>();
        
        
        MyStats.Death += Death;
    }
    
    void Start()
    {
        普攻 = ASC.AddAbility(MyStats.NormalAttack);
        普攻实例 = ASC.GetLiveAbility(普攻) as GA_BaseAttack;
        
        停止攻击();
        停止移动();
        UpdateTimerHandle = TimerSubsystem.GetSubsystem().AddTimer(检测周期时间, true, false, LongTimeUpdate);

        foreach (GameAbility PSkill in MyStats.PSkills)
        {
            MyStats.PSkillsHandle.Add(ASC.AddAbility(PSkill));
        }
    }
    
    void Update()
    {
        if (ASC.Tags.HasTagExact(TDGameTags.IsDead))
        {
            return;
        }
        
        UpdateMotionState();
    }
    
    void LongTimeUpdate()
    {
        AutoTriggerAbility();
        UpdateAttackState();
    }
    
    
    
    void Death()
    {
        if(!ASC.Tags.HasTagExact(TDGameTags.IsDead)) ASC.Tags.AddTag(TDGameTags.IsDead);
        停止攻击();
        停止移动();
        MyTarget = null;
    }
    //这东西能不能可以重写 这样有亡语技能的单位死后先看看有没有亡语类技能 执行完亡语后再call death
}
