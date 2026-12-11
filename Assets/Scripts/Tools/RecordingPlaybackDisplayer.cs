using UnityEngine;

public class RecordingPlaybackDisplayer : MonoBehaviour
{
    public RecordingManager recordingManager;
    private void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        if (recordingManager.recordingStatus == RecordingStatus.PlayingRecording && recordingManager.currentPlaybackFrame != null)
        {
            Graphics.Blit(recordingManager.currentPlaybackFrame, destination);

            return;
        }

        Graphics.Blit(source, destination);
    }
}
