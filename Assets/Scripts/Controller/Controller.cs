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
    
    
    Vector3 移动目标地点;
    bool 手动移动指令;
    
    
    public float 最大转向速度;
    public float 最小转向速度;
    public Vector3? 面向位置;
    
    
    public FAbilityHandle 普攻;
    GA_BaseAttack 普攻实例;
    
    
    
    float 检测时间 = 0.0f;
    float 当前检测时间 = 0.1f;
    
    
    void Awake()
    {
        MyStats = GetComponent<CharacterStats>();
        寻敌系统 = GetComponent<SearchingTarget>();
        ASC = GetComponent<AbilitySystemComponent>();
        寻路系统 = GetComponentInParent<FollowerEntity>();
        动画控制器 = GetComponent<Animator>();
        
        普攻 = ASC.AddAbility(MyStats.NormalAttack);
        普攻实例 = ASC.GetLiveAbility(普攻) as GA_BaseAttack;
        
        //MyStats.Death += Death;
    }
    
    void Start()
    {
        停止攻击();
        停止移动();
    }
    
    void Update()
    {
        检测时间 += Time.deltaTime;
        if(检测时间 >= 当前检测时间)
        {
            检测时间 = 0.0f;
            检测技能触发();
        }

        if (ASC.Tags.HasTagExact(TDGameTags.IsDead))
        {
            Death();
            return;
        }

        if(MyTarget != null && 
        !ASC.Tags.HasTagExact(TDGameTags.IsStun) &&
        !ASC.Tags.HasTagExact(TDGameTags.IsUsingSkill) &&
        !ASC.Tags.HasTagExact(TDGameTags.IsUsingPSkill))
        {
            朝向();
        }
        
        UpdateMoveState();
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
    
    void 朝向()
    {
        if(MyTarget != null)
        {
            Vector3 Facing = MyTarget.transform.position;
            Facing.y = MyStats.transform.position.y;
            LookAtTarget(Facing);
        }
    }

    public void LookAtTarget(Vector3 Target)
    {
        Vector3 Direction = Target - transform.position;
        Direction.y = 0f;

        if(Direction.sqrMagnitude < 0.01f) return;

        Quaternion TargetRotation = Quaternion.LookRotation(Direction);

        float Angle = Quaternion.Angle(transform.parent.rotation, TargetRotation);

        float 转向速度 = Mathf.Lerp(最小转向速度, 最大转向速度, Angle / 180f);

        transform.parent.rotation = Quaternion.RotateTowards(transform.parent.rotation, TargetRotation, 转向速度 * Time.deltaTime);
    }


    public void SetMoveTargetLocation(Vector3 TargetLocation, bool IsManual = true)
    {
        if (TargetLocation == 移动目标地点)
        {
            寻路系统.SetPath(null);
            停止移动();
            手动移动指令 = false;
            return;
        }
        移动目标地点 = TargetLocation;
        手动移动指令 = IsManual;
        MyTarget = null;
        开始移动();
        寻路系统.SetDestination(移动目标地点);
    }
}
