// 用于演示被动技能
// 作用：当每次被命中的时候恢复一些生命值

using UnityEngine;

[CreateAssetMenu(fileName = "测试被动技能", menuName = "Scriptable GAS/测试被动技能")]
public class GA_Test_Passive : GameAbility, ISerializationCallbackReceiver
{
    public float HealAmount = 10.0f;

    public float HealCooldown = 0.2f;

    /* ---- 运行时上下文 ---- */
    private CharacterStats MyStats;
    private FTimerHandle CooldownHandle; // 冷却结束标记


    private void OnValidate()
    {
        Policy = InstantiationPolicy.OnGranted;
    }

    public void OnAfterDeserialize()
    {
        Policy = InstantiationPolicy.OnGranted;
    }
    public void OnBeforeSerialize() { }
    


    /* ---- 生命周期 ---- */
    public override void OnGranted()
    {
        base.OnGranted();

        if (!Owner) return;

        MyStats = Owner.GetComponent<CharacterStats>();
        //if (!MyStats) MyStats = Owner.GetComponentInParent<CharacterStats>();

        if (!MyStats) return;

        Owner.AbilityEvent += (TDGameTags.AbilityReceiveDamage, OnReceiveDamage);
    }


    public override void OnRemoveAbility()
    {
        base.OnRemoveAbility();

        // 反注册受击监听,否则实例被 Destroy 后监听还留在 Owner 的事件表上
        if (Owner) Owner.AbilityEvent -= (TDGameTags.AbilityReceiveDamage, (AbilityEventData Data) =>
        {
            Owner.ActivateAbility(Handle);
        });

        CooldownHandle = default;
        MyStats = null;
    }

    public override bool CanActivate()
    {
        if (!base.CanActivate()) return false;
        if (!this || !MyStats) return false;
        if (MyStats.IsDead) return false;
        if (!IsCooldownReady()) return false;
        return true;
    }

    public override void Activate()
    {
        base.Activate();
        RestoreHealth();
    }


    private void OnReceiveDamage(AbilityEventData Data)
    {
        if (!this || !MyStats) return;
        if (MyStats.IsDead) return;
        if (!IsCooldownReady()) return;

        RestoreHealth();
    }


    private bool IsCooldownReady()
    {
        if (HealCooldown <= 0.0f) return true;

        // 还在冷却
        if (CooldownHandle.IsValid()) return false;

        CooldownHandle = LongTimeManager.AddTimer(HealCooldown, false, false, () => { });
        return true;
    }


    private void RestoreHealth()
    {
        float MaxHealth = MyStats.GetModifiedValue(TDGameTags.MaxHealth);

        float NewHealth = Mathf.Min(MyStats.CurrentHealth + HealAmount, MaxHealth);

        float Healed = NewHealth - MyStats.CurrentHealth;
        if (Healed <= 0.0f) return;

        // Health 的基础值就是 CurrentHealth，等价于 DecreaseHealth 的逆操作
        MyStats.SetBaseStat(TDGameTags.Health, NewHealth);

        Debug.Log($"[{name}] 回血 {Healed:0.#} 点生命 ");
    }
}