// 角色控制器的技能部分

using Pathfinding;
using TDGameLibrary;
using UnityEngine;

public interface IAutoTriggerInterface
{
    // 注意，不要动 GA 里原始数据
    void TryToAutoTrigger(Controller TC);
}

public partial class Controller : MonoBehaviour
{
    void UpdateAttackState()
    {
        if (ASC.Tags.HasTagExact(TDGameTags.IsStun) || ASC.Tags.HasTagExact(TDGameTags.IsDead))
        {
            停止攻击();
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

    void AutoTriggerAbility()
    {
        if (!ASC.GetAbilityHandleByTag(TDGameTags.AbilityAutoTrigger, out var Handles)) return;
        foreach (FAbilityHandle Handle in Handles)
        {
            if (!ASC.GetAbilitySpec(Handle, out var Spec)) continue;
            var GA = Spec.Instance as IAutoTriggerInterface;
            if (GA == null) continue;
            ASC.ExecuteWithContext(Spec, GA.TryToAutoTrigger, this);
        }
    }
}