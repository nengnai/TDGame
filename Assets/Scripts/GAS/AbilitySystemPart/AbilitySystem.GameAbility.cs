// ASC 的 GA 实现部分

using UnityEngine;
using System.Collections.Generic;
using System;
using TDGameLibrary;

// 技能句柄
public struct FAbilityHandle // : IEquatable<FAbilityHandle> 也许以后需要比较?
{
    private readonly uint HandleID;
    
    private FAbilityHandle(uint ID)
    {
        HandleID = ID;
    }
    
    public static FAbilityHandle Create(ref uint _abilityID)
    {
        if (_abilityID == 0) { _abilityID = 1; } // 0 是无效值,永不发出
        
        return new FAbilityHandle(_abilityID++);
    }
    
    public bool IsValid => HandleID != 0;
        
    public override int GetHashCode() => (int)HandleID;
    
    public override string ToString() => IsValid ? HandleID.ToString() : "Invalid";
    
    public static readonly FAbilityHandle Invalid = default;
}


public partial class AbilitySystemComponent : MonoBehaviour
{
    private readonly Dictionary<FAbilityHandle, GameAbilitySpec> HandleToSpec = new();
    private readonly Dictionary<FGameTag, HashSet<FAbilityHandle>> TagToSpec = new();
    
    private readonly HashSet<GameAbilitySpec> EndBuffer = new();
    
    private bool bIsAbilityActivating; // 重入保护
    
    private uint AbilityID;
    
    
    /*
     * 查询
     */
    public bool GetAbilityHandleByTag(FGameTag Tag, out HashSet<FAbilityHandle> Handles) 
        => TagToSpec.TryGetValue(Tag, out Handles);
    
    public bool GetAbilitySpec(FAbilityHandle Handle, out GameAbilitySpec Spec) 
        => HandleToSpec.TryGetValue(Handle, out Spec);
    
    public bool IsAbilityActive(FAbilityHandle Handle) 
        => HandleToSpec.TryGetValue(Handle, out GameAbilitySpec Spec) && Spec.IsActive;
    
    public GameAbility GetLiveAbility(FAbilityHandle Handle) 
        => HandleToSpec.TryGetValue(Handle, out GameAbilitySpec Spec) ? Spec.Instance : null;
    
    public void GetActiveSpecs(List<GameAbilitySpec> Out)
    {
        if (Out == null) return;
        
        Out.Clear();
        foreach (GameAbilitySpec Spec in HandleToSpec.Values)
        {
            if (Spec.IsActive) Out.Add(Spec);
        }
    }
    
    
    
    public FAbilityHandle AddAbility(GameAbility Config)
    {
        if (Config == null) return FAbilityHandle.Invalid;

        FAbilityHandle Handle = FAbilityHandle.Create(ref AbilityID);
        GameAbilitySpec Spec = new(Config, Handle);
        
        // 添加句柄到实例的数据
        HandleToSpec.Add(Handle, Spec);
        // 添加 Tag 到实例的数据
        foreach (FGameTag OwnTag in Config.OwnTags)
        {
            TagToSpec.TryGetValue(OwnTag, out var Specs);
            Specs ??= new();
            Specs.Add(Handle);
        }

        switch (Config.Policy)
        {
            case GameAbility.InstantiationPolicy.Static:
            {
                Spec.Instance = Config; // 资产本身就是实例:授予时不写任何字段
                break;
            }
            case GameAbility.InstantiationPolicy.OnActivate:
            {
                Spec.Instance = null;
                break;
            }
            default:
            {
                // 默认为 OnGranted
                Spec.Instance = Instantiate(Config);
                ExecuteWithContext(Spec, Spec.Instance.OnGranted);
                break;
            }
        }

        return Handle;
    }


    public void RemoveAbility(FAbilityHandle Handle)
    {
        if (!HandleToSpec.TryGetValue(Handle, out GameAbilitySpec Spec)) { return; }
        
        EndAbility(Handle);
        
        HandleToSpec.Remove(Handle);
        foreach (FGameTag OwnTag in Spec.Config.OwnTags)
        {
            if (!TagToSpec.TryGetValue(OwnTag, out var Specs)) continue;
            Specs.Remove(Handle);
            if (Specs.Count <= 0) TagToSpec.Remove(OwnTag);
        }
        
        // 调用移除函数
        Spec.GetRunningAbility().OnRemoveAbility();
        
        if (Spec.Config.Policy == GameAbility.InstantiationPolicy.OnGranted && Spec.Instance != null)
        {
            
            Destroy(Spec.Instance); // OnActivate 的实例已在 ShutdownAbility 里销毁
        }
        
        Spec.Instance = null;
    }


    public bool ActivateAbility(FAbilityHandle Handle, in GeneralDataContainer ActiveData = null)
    {
        if (!HandleToSpec.TryGetValue(Handle, out GameAbilitySpec Spec)) { return false; }

        return ActivateAbility(Spec, ActiveData);
    }
    public bool ActivateAbility(GameAbilitySpec Spec, in GeneralDataContainer ActiveData = null)
    {
        if (bIsAbilityActivating) { return false; }
        
        if (Spec.IsActive) { return false; } // 已激活:一次字典命中,不靠标签判断
        
        // 判断是否可以激活
        {
            GameAbility TempInstance = Spec.Instance ?? Spec.Config;
            BindContext(Spec, TempInstance);
            bool bCanActivate = TempInstance.CanActivate() && TempInstance.CheckTargetData(ActiveData);
            UnbindContext(Spec, TempInstance);
            if (!bCanActivate) { return false; }
        }
        
        // 被正在激活技能的 BlockingTags 阻止?
        foreach (GameAbilitySpec CheckSpec in HandleToSpec.Values)
        {
            if (!CheckSpec.IsActive || !CheckSpec.Instance) { continue; }
            if (CheckSpec.Instance.BlockingTags.IsEmpty) { continue; }
            if (CheckSpec.Instance.BlockingTags.MatchAnyContainer(Spec.Config.OwnTags)) { return false; }
        }
        
        // 用于获取 GA实例
        GameAbility Live = Spec.Instance;
        if (Spec.Config.Policy == GameAbility.InstantiationPolicy.OnActivate)
        {
            Live = Instantiate(Spec.Config);
            Spec.Instance = Live;
            ExecuteWithContext(Spec, Live.OnGranted);
        }
        if (!Live) { return false; }

        // 计算所有需要打断的 GA
        EndBuffer.Clear();
        foreach (FGameTag CheckTag in Live.CancelTags)
        {
            TagToSpec.TryGetValue(CheckTag, out var Specs);
            if (Specs == null) continue;
            foreach (FAbilityHandle CheckSpec in Specs)
            {
                EndBuffer.Add(HandleToSpec[CheckSpec]);
            }
        }

        bIsAbilityActivating = true;
        try
        {
            foreach (GameAbilitySpec EndSpec in EndBuffer)
            {
                EndAbility(EndSpec.Handle);
            }
            EndBuffer.Clear();
            
            Tags.AppendTags(Live.OwnTags); // 挂自己的标签
            
            Spec.IsActive = true;
            ExecuteWithContext(Spec, Live.Activate, ActiveData);
        }
        finally
        {
            bIsAbilityActivating = false;
        }

        return true;
    }


    public bool EndAbility(FAbilityHandle Handle)
    {
        if (!HandleToSpec.TryGetValue(Handle, out GameAbilitySpec Spec)) { return false; }
        if (!Spec.IsActive || !Spec.Instance) { return false; }
        
        ExecuteWithContext(Spec, Spec.Instance.EndAbility);

        return true;
    }


    public void CancelAbility(FAbilityHandle Handle)
    {
        if (!HandleToSpec.TryGetValue(Handle, out GameAbilitySpec Spec)) { return; }
        if (!Spec.IsActive || !Spec.Instance) { return; }

        ExecuteWithContext(Spec, Spec.Instance.Cancel);

        if (Spec.IsActive) { EndAbility(Handle); }
    }

    

    // GA 回调入口
    public void ShutdownAbility(GameAbility Live)
    {
        if (!Live || !HandleToSpec.TryGetValue(Live.Handle, out GameAbilitySpec Spec)) { return; }

        if (!Spec.IsActive) { return; }

        Tags.RemoveTags(Live.OwnTags);
        Spec.IsActive = false;

        if (Spec.Config.Policy == GameAbility.InstantiationPolicy.OnActivate)
        {
            Destroy(Live);
            Spec.Instance = null;
        }
    }

    
    /*
     * 工具函数
     * 用于读取或检测一些数据的
     */
    private void ExecuteWithContext(GameAbilitySpec spec, Action action)
    {
        BindContext(spec, spec.Instance);
        try { action(); }
        finally { UnbindContext(spec, spec.Instance); }
    }
    private void ExecuteWithContext<T>(GameAbilitySpec spec, Action<T> action, T arg)
    {
        BindContext(spec, spec.Instance);
        try { action(arg); }
        finally { UnbindContext(spec, spec.Instance); }
    }
    
    // 只有 CanActivate / Activate / EndAbility 调用前绑上下文(GA 内部直接读 Owner/Handle)
    private void BindContext(GameAbilitySpec Spec, GameAbility Target)
    {
        Target.Owner = this;
        Target.Handle = Spec.Handle;
    }

    private static void UnbindContext(GameAbilitySpec Spec, GameAbility Target)
    {
        if (Spec.Config.Policy != GameAbility.InstantiationPolicy.Static) { return; }

        Target.Owner = null;
        Target.Handle = FAbilityHandle.Invalid;
    }
}
