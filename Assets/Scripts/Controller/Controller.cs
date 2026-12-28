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
        
        普攻 = ASC.AddAbility(MyStats.NormalAttack);
        普攻实例 = ASC.GetLiveAbility(普攻) as GA_BaseAttack;
        
        MyStats.Death += Death;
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

        if (ASC.Tags.HasTagExact(TDGameTags.IsDead)) return;
        
        UpdateMoveState();
    }





    void 检测技能触发()
    {
        MyStats.NormalAttack.Activate();

        if(MyStats.PSkills.Count == 0) return;

        foreach(var PSkill in MyStats.PSkills)
        {
            PSkill.Activate();
        }
    }





    void Death()
    {
        if(!ASC.Tags.HasTagExact(TDGameTags.IsDead)) ASC.Tags.AddTag(TDGameTags.IsDead);
        停止攻击();
        停止移动();
        MyTarget = null;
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
