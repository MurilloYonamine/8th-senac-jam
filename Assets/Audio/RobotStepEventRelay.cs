using UnityEngine;

public class RobotStepEventRelay : MonoBehaviour
{
    private RobotFootstepAudio _passosAudio;
    private void Awake()
    {
        _passosAudio = GetComponentInParent<RobotFootstepAudio>();
    }

    public void PlayStep()
    {
        if (_passosAudio != null)
            _passosAudio.PlayStep();
    }
}
