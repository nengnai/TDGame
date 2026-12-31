// 角色控制器的技能部分

using Pathfinding;
using TDGameLibrary;
using UnityEngine;

public partial class Controller : MonoBehaviour
{
    void UpdateAttackState()
    {
        if (ASC.Tags.HasTagExact(TDGameTags.IsStun) || ASC.Tags.HasTagExact(TDGameTags.IsDead))
        {
            停止攻击();
        }
    }
    void 检测技能触发()
    {
        MyTarget = SearchingTarget.ScanWithWeapon(普攻实例);
        ASC.ActivateAbility(普攻);
        if(MyStats.PSkills.Count == 0) return;

        foreach(var PSkill in MyStats.PSkillsHandle)
        {
            ASC.ActivateAbility(PSkill);
        }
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
}