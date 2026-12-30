// 角色控制器主要实现

using Pathfinding;
using UnityEngine;

public partial class Controller : MonoBehaviour
{
    CharacterStats MyStats;
    [HideInInspector] public CharacterStats MyTarget;
    SearchingTarget 寻敌系统;
    AbilitySystemComponent ASC;
    FollowerEntity 寻路系统;
    [HideInInspector]public Animator 动画控制器;
    
    
    
    public FAbilityHandle 普攻;
    GA_BaseAttack 普攻实例;
    
    
    private FTimerHandle UpdateTimerHandle;
    private const float 检测周期时间 = 0.1f;
    
    
    void Awake()
    {
        MyStats = GetComponent<CharacterStats>();
        寻敌系统 = GetComponent<SearchingTarget>();
        ASC = GetComponent<AbilitySystemComponent>();
        寻路系统 = GetComponentInParent<FollowerEntity>();
        动画控制器 = GetComponent<Animator>();
        
        普攻 = ASC.AddAbility(MyStats.NormalAttack);
        普攻实例 = ASC.GetLiveAbility(普攻) as GA_BaseAttack;
        
        MyStats.Death += Death;
    }
    
    void Start()
    {
        停止攻击();
        停止移动();
        UpdateTimerHandle = TimerSubsystem.GetSubsystem().AddTimer(检测周期时间, true, false, LongTimeUpdate);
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
        检测技能触发();
        UpdateAttackState();
    }
    
    
    
    void 检测技能触发()
    {
        ASC.ActivateAbility(普攻);
        if(MyStats.PSkills.Count == 0) return;

        foreach(GameAbility PSkill in MyStats.PSkills)
        {
            FAbilityHandle PSkills = ASC.AddAbility(PSkill); 
            ASC.ActivateAbility(PSkills);
            ASC.RemoveAbility(PSkills);
        }
    }
    
    
    
    void Death()
    {
        if(!ASC.Tags.HasTagExact(TDGameTags.IsDead)) ASC.Tags.AddTag(TDGameTags.IsDead);
        停止攻击();
        停止移动();
        MyTarget = null;
    }
}
