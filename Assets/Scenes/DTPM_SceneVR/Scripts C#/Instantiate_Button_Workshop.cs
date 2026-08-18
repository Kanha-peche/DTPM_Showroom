//the goal is to instantiate the prefab of each workshop when clicking on the button

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

public class Instantiate_Button_Workshop : MonoBehaviour
{
    [System.Serializable]
    public class Workshop
    {
        public Button button;
        public GameObject workshopObject;
        public Transform spawnPoint;
        public VideoPlayer introVideo; // Optional: leave empty if the workshop has no intro video.
    }

    public List<Workshop> workshops = new List<Workshop>();

    private void Start()
    {
        foreach (Workshop workshop in workshops)
        {
            // Make sure no intro video plays on launch.
            if (workshop.introVideo != null)
            {
                workshop.introVideo.playOnAwake = false;
                workshop.introVideo.Stop();
            }

            Workshop current = workshop;
            current.button.onClick.AddListener(() => Teleport(current));
        }
    }

    private void Teleport(Workshop workshop)
    {
        Vector3 position = workshop.workshopObject.transform.position;
        position.y = workshop.spawnPoint.position.y;
        workshop.workshopObject.transform.position = position;

        if (workshop.introVideo != null)
        {
            workshop.introVideo.Play();
        }

        Destroy(workshop.button.gameObject);
    }
}
