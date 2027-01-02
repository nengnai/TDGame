using UnityEngine;
using Animancer;
public class CA : MonoBehaviour
{
    public AnimancerComponent Animancer;

    public AnimationClip Idle;
    public AnimationClip Attack;

    void Start()
    {
        Animancer.Play(Idle);
    }

    public void PlayAttack()
    {
        Animancer.Play(Attack);
    }
}