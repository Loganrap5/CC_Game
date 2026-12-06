using UnityEngine;
using FMODUnity;
using FMOD.Studio;

public class AnimationAudio : MonoBehaviour
{
    [Header("FMOD")]
    [SerializeField] private EventReference choppingSound;

    [Header("Animation")]
    [SerializeField] private Animator animator;
    [SerializeField] private string choppingStateName = "Beep_Chopping";

    private EventInstance choppingInstance;
    private bool soundPlaying = false;

    private void Update()
    {
        // Check if the chopping animation is currently playing
        AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);

        bool isChopping = state.IsName(choppingStateName);

        if (isChopping && !soundPlaying)
        {
            StartChoppingSound();
        }
        else if (!isChopping && soundPlaying)
        {
            StopChoppingSound();
        }
    }

    private void StartChoppingSound()
    {
        choppingInstance = RuntimeManager.CreateInstance(choppingSound);
        choppingInstance.start();

        soundPlaying = true;
    }

    private void StopChoppingSound()
    {
        if (choppingInstance.isValid())
        {
            choppingInstance.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
            choppingInstance.release();
        }

        soundPlaying = false;
    }

    private void OnDisable()
    {
        StopChoppingSound();
    }
}