using Pathfinding;
using TDGameLibrary;
using UnityEngine;
using UnityEngine.EventSystems;

public class AnimationController : MonoBehaviour
{

    Animator 动画控制器;
    FollowerEntity 寻路系统;
    AbilitySystemComponent ASC;
    CharacterStats MyStats;
    Controller 控制器;






    void Awake()
    {
        动画控制器 = GetComponent<Animator>();
        寻路系统 = GetComponentInParent<FollowerEntity>();
        ASC = GetComponent<AbilitySystemComponent>();
        MyStats = GetComponent<CharacterStats>();
        控制器 = GetComponent<Controller>();

        动画控制器.CrossFade("Idle", 0.1f, 0);

        MyStats.Death += Death;

        MyStats.AnimatorEvent += (TDGameTags.AnimatorFireEvent, ShootAnim);
        MyStats.AnimatorEvent += (TDGameTags.AnimatorAttackEndEvent, AimDownAnim);
        MyStats.AnimatorEvent += (TDGameTags.AnimatorRevivedEvent, RevivedAnim);
    }

    void Update()
    {
        动画控制器.SetFloat("MoveSpeed", 寻路系统.velocity.magnitude);
        动画控制器.SetBool("HasTarget", 控制器.MyTarget != null);
    }

    void ShootAnim(AnimatorEventData AnimData)
    {
        动画控制器.SetTrigger("Shoot");
    }

    void AimDownAnim(AnimatorEventData AnimData)
    {
        动画控制器.SetTrigger("AttackEnd");
    }




    void Death()
    {
        动画控制器.SetTrigger("Dead");
    }

    void RevivedAnim(AnimatorEventData AnimData)
    {
        动画控制器.CrossFade("Idle", 0.1f, 0);
    }

}
