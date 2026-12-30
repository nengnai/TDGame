// 角色控制器的移动部分

using Pathfinding;
using UnityEngine;

public partial class Controller : MonoBehaviour
{
    private bool HasPathCache = false;
    
    Vector3 移动目标地点;
    bool 手动移动指令;
    
    public float 最大转向速度 = 2000.0f;
    public float 最小转向速度 = 20.0f;
    public Vector3? 面向位置;
    
    void UpdateMotionState()
    {
        // 更新朝向
        if(MyTarget != null && GetCanRotate())
        {
            Vector3 Facing = MyTarget.transform.position;
            Facing.y = MyStats.transform.position.y;
            LookAtTarget(Facing);
        }
        
        
        // 移动更新
        // 判定是否在移动,以及是否走完
        if (寻路系统.hasPath && 寻路系统.reachedDestination)寻路系统.SetPath(null);
        if (寻路系统.hasPath != HasPathCache)
        {
            HasPathCache = 寻路系统.hasPath;
            if (!HasPathCache)
            {
                停止移动();
                手动移动指令 = false;
                return;
            }
        }
        
        // 不能走的话就停止
        if (!GetCanMove())
        {
            寻路系统.isStopped = true;
            return;
        }
        寻路系统.isStopped = false;
        
        // 移动的话给他加上移动 Tag 
        if (GetIsMoving()) ASC.Tags.AddTag(TDGameTags.IsMove);
        else ASC.Tags.RemoveTag(TDGameTags.IsMove);
        
        // 自动追击
        if (MyTarget && !手动移动指令)
        {
            var TargetDistance = Vector3.Distance(MyStats.transform.position, MyTarget.transform.position);
            if(TargetDistance > MyStats.ShootRange
               && TargetDistance <= MyStats.DetectRange)
            {
                if(!ASC.Tags.HasTagExact(TDGameTags.IsMove)) 开始移动();
                寻路系统.SetDestination(MyTarget.transform.position);
            }
            else if(TargetDistance > MyStats.DetectRange)
            {
                if (ASC.Tags.HasTagExact(TDGameTags.IsMove)) 停止移动();
                MyTarget = null;
            }
            else
            {
                if (ASC.Tags.HasTagExact(TDGameTags.IsMove)) 停止移动();
                面向位置 = MyTarget.transform.position;
                //@todo:将攻击移出 Move 文件
                开始攻击();
            }
        }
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


    public void 设置移动地点(Vector3 TargetLocation, bool IsManual = true)
    {
        if(ASC.Tags.HasTagExact(TDGameTags.IsDead)) return;
        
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
    
    
    /*
     * 获取状态
     */
    bool GetIsMoving()
        => 寻路系统.hasPath && !寻路系统.isStopped;
    
    
    
    /*
     * 获取各种行为的条件
     */
    public bool GetCanMove() 
        =>!ASC.Tags.HasTagExact(TDGameTags.IsStun);
    
    
    public bool GetCanRotate()
        => !ASC.Tags.HasTagExact(TDGameTags.IsStun)
           && !ASC.Tags.HasTagExact(TDGameTags.IsUsingSkill)
           && !ASC.Tags.HasTagExact(TDGameTags.IsUsingPSkill);
}
