// 角色控制器主要实现

using Pathfinding;
using UnityEngine;

public partial class Controller : MonoBehaviour
{
    CharacterStats MyStats;
    [HideInInspector] public CharacterStats MyTarget;
    AbilitySystemComponent ASC;
    FollowerEntity 寻路系统;
    [HideInInspector]public Animator 动画控制器;
    
    
    
    public FAbilityHandle 普攻;
    GA_BaseAttack 普攻实例;
    //忘了这个干啥用的

    public FAbilityHandle 被动技能;
    
    
    private FTimerHandle UpdateTimerHandle;
    private const float 检测周期时间 = 0.1f;
    
    
    void Awake()
    {
        MyStats = GetComponent<CharacterStats>();
        ASC = GetComponent<AbilitySystemComponent>();
        寻路系统 = GetComponentInParent<FollowerEntity>();
        动画控制器 = GetComponent<Animator>();
        
        普攻 = ASC.AddAbility(MyStats.NormalAttack);
        普攻实例 = ASC.GetLiveAbility(普攻) as GA_BaseAttack;
        foreach(GameAbility PSkills in MyStats.PSkills) ASC.AddAbility(PSkills);
        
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
        ASC.ActivateAbility(被动技能);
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
