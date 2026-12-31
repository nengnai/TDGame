using UnityEngine;
using System.Collections.Generic;
using System;
using TDGameLibrary;


public struct AbilityEventData
{

}

public class GameAbilitySpec
{
    public readonly GameAbility Config; // 配置资产
    public readonly FAbilityHandle Handle; // 句柄

    public GameAbility Instance; // 运行实例

    public bool IsActive; // 激活状态的唯一真源(GA 不另存一份)

    public GameAbilitySpec(GameAbility InConfig, FAbilityHandle InHandle)
    {
        Config = InConfig;
        Handle = InHandle;
    }

    public GameAbility GetRunningAbility()
    {
        if (!Instance) return Config;
        return Instance;
    }
}

public partial class AbilitySystemComponent : MonoBehaviour
{
    /* Tag */
    [NonSerialized]
    public readonly GameTagContainer Tags = new();
    
    /* 事件总线 */
    public EventSystem<AbilityEventData> AbilityEvent = new();
    
    /* 循环专用 Buffer */
    private readonly List<GameAbilitySpec> TickAbilityBuffer = new();
    private readonly List<GameEffect> TickEffectBuffer = new();

    private void Update()
    {
        TickAbilityBuffer.Clear();
        GetActiveSpecs(TickAbilityBuffer);
        foreach (GameAbilitySpec Spec in TickAbilityBuffer)
        {
            if (!Spec.IsActive || !Spec.Instance) continue;
            Spec.Instance.OnTick();
        }

        TickEffectBuffer.Clear();
        TickEffectBuffer.AddRange(EffectInstances.Values);
        foreach(var Target in TickEffectBuffer)
        {
            Target.OnTick();
        }
    }
}