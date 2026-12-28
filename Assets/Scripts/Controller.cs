using Pathfinding;
using Unity.Entities.UniversalDelegates;
using UnityEngine;

public class Controller : MonoBehaviour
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



    float 检测时间 = 0f;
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
            检测技能触发();
        }
        


        if(寻路系统.hasPath && !ASC.Tags.HasTagExact(TDGameTags.IsStun) && !ASC.Tags.HasTagExact(TDGameTags.IsDead))
        {
            停止攻击();
            if(!ASC.Tags.HasTagExact(TDGameTags.IsMove)) ASC.Tags.AddTag(TDGameTags.IsMove);


            if (寻路系统.reachedDestination && 寻路系统.hasPath)
            {
                寻路系统.SetPath(null);
                停止移动();
                手动移动指令 = false;
            }
        }


        if (MyTarget && !手动移动指令)
        {
            if(Vector3.Distance(MyStats.transform.position, MyTarget.transform.position) > MyStats.ShootRange &&
                Vector3.Distance(MyStats.transform.position, MyTarget.transform.position) <= MyStats.DetectRange)
            {
                if(!ASC.Tags.HasTagExact(TDGameTags.IsMove)) 开始移动();
                寻路系统.SetDestination(MyTarget.transform.position);
            }
            else if(Vector3.Distance(MyStats.transform.position, MyTarget.transform.position) > MyStats.DetectRange)
            {
                if (ASC.Tags.HasTagExact(TDGameTags.IsMove)) 停止移动();
                MyTarget = null;
            }
            else
            {
                if (ASC.Tags.HasTagExact(TDGameTags.IsMove)) 停止移动();
                面向位置 = MyTarget.transform.position;
                开始攻击();
            }
        }
        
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




    void 停止移动()
    {
        if (!ASC.Tags.HasTagExact(TDGameTags.IsMove)) { return; }
        
        寻路系统.updateRotation = false;

        var Policy = 寻路系统.autoRepath;
        Policy.mode = AutoRepathPolicy.Mode.Never;
        寻路系统.autoRepath = Policy;
        ASC.Tags.RemoveTag(TDGameTags.IsMove);


        var setting = 寻路系统.rvoSettings;
        setting.locked = true;
        setting.priority = 1f;
        寻路系统.rvoSettings = setting;
        

        寻路系统.SetPath(null);
    }


    void 开始移动()
    {
        停止攻击();
        
        面向位置 = null;
        寻路系统.updateRotation = true;

        var Policy = 寻路系统.autoRepath;
        Policy.mode = AutoRepathPolicy.Mode.Dynamic;
        寻路系统.autoRepath = Policy;
        ASC.Tags.AddTag(TDGameTags.IsMove);


        var setting = 寻路系统.rvoSettings;
        setting.locked = false;
        setting.priority = 0.5f;
        寻路系统.rvoSettings = setting;
    }


    void 停止攻击()
    {
        if (!ASC.IsAbilityActive(普攻)) { return; }
        
        ASC.EndAbility(普攻);
        ASC.Tags.RemoveTag(TDGameTags.IsAttack);     
    }

    void 开始攻击()
    {
        ASC.ActivateAbility(普攻);
        ASC.Tags.AddTag(TDGameTags.IsAttack);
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
