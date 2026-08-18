using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(XRSimpleInteractable))]

public class Instantiate_workshop4 : MonoBehaviour
{
    [Header("the gameobject to destroy after collision")]
    [SerializeField] private GameObject gameobject;

    [Header("Float target")]
    [SerializeField] private Transform target;       // empty GameObject with the box collider
    [SerializeField] private float floatSpeed = 2f;

    [Header("Explosion")]
    [SerializeField] private ParticleSystem explosion;
    [SerializeField] private ParticleSystem explosion2;

    [Header("Workshop reveal")]
    [SerializeField] private Transform spawnPoint;   // the initial spawnpoint
    [SerializeField] private GameObject workshop;    // the rest of the workshop to reveal

    private bool floating;

    private Rigidbody rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    private void OnEnable()
    {
        GetComponent<XRSimpleInteractable>().selectEntered.AddListener(OnClicked);
    }

    private void OnDisable()
    {
        GetComponent<XRSimpleInteractable>().selectEntered.RemoveListener(OnClicked);
    }

    private void OnClicked(SelectEnterEventArgs args)
    {
        floating = true;
    }

    private void Update()
    {
        if (!floating) return;

        Vector3 next = Vector3.MoveTowards(
        rb.position, target.position, floatSpeed * Time.fixedDeltaTime);
        rb.MovePosition(next);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!floating || other.transform != target) return;

        floating = false;

        Debug.Log("Playing particles systems");
        if (explosion != null) explosion.Play();
        if (explosion2 != null) explosion2.Play();

        Vector3 pos = workshop.transform.position;
        pos.y = spawnPoint.position.y;   // teleport the workshop to the spawnpoint's Y
        workshop.transform.position = pos;

        Destroy(gameobject);
    }
}
