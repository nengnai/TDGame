// 角色控制器的移动部分

using Pathfinding;
using UnityEngine;

public partial class Controller : MonoBehaviour
{
    private bool IsMovingCache = false;
    
    void UpdateMoveState()
    {

        动画控制器.SetFloat("MoveSpeed", 寻路系统.velocity.magnitude);

        // 判定是否在移动,以及是否走完
        if (GetIsMoving() != IsMovingCache)
        {
            IsMovingCache = GetIsMoving();
            if (!GetIsMoving() || 寻路系统.reachedDestination)
            {
                if (寻路系统.reachedDestination) 寻路系统.SetPath(null);
                停止移动();
                手动移动指令 = false;
                return;
            }
        }


        if (ASC.Tags.HasTagExact(TDGameTags.IsStun))
        {
            寻路系统.isStopped = true;
            return;
        }
        寻路系统.isStopped = false;
        
        if(!ASC.Tags.HasTagExact(TDGameTags.IsMove)) ASC.Tags.AddTag(TDGameTags.IsMove);
        
        //@todo:研究一下这个能不能删
        /*if(寻路系统.hasPath && !ASC.Tags.HasTagExact(TDGameTags.IsStun) && !ASC.Tags.HasTagExact(TDGameTags.IsDead))
        {
            if (寻路系统.reachedDestination && 寻路系统.hasPath)
            {
                寻路系统.SetPath(null);
                停止移动();
                手动移动指令 = false;
            }
        }*/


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

    bool GetIsMoving()
    {
        return 寻路系统.hasPath;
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
