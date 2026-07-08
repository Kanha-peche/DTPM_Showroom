using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Manages the Showroom space. Each selection button spawns a Tutorial Player
/// prefab (Instantiate). While a player exists, every selection button is hidden.
/// The player's "Fermer" button destroys the instance, which brings the buttons
/// back. Only one Tutorial Player can exist at a time.
/// </summary>
public class ScreenAppearing : MonoBehaviour
{
    [System.Serializable]
    public class ShowroomItem
    {
        [Tooltip("The TextMeshPro button that spawns this motion design.")]
        public Button selectionButton;

        [Tooltip("The Tutorial Player PREFAB to instantiate (not a scene object).")]
        public GameObject tutorialPlayerPrefab;
    }

    [Header("One entry per motion design (6 total)")]
    [SerializeField] private List<ShowroomItem> items = new List<ShowroomItem>();

    [Header("Spawning")]
    [Tooltip("Where the Tutorial Player appears. If empty, uses the prefab's own transform.")]
    [SerializeField] private Transform spawnPoint;

    [Tooltip("Name of the close button inside the prefab.")]
    [SerializeField] private string closeButtonName = "Fermer";

    // The player currently displayed (null when the menu is showing).
    private GameObject currentPlayer;

    private void Start()
    {
        foreach (ShowroomItem item in items)
        {
            ShowroomItem captured = item; // local capture for the lambda
            if (captured.selectionButton != null)
                captured.selectionButton.onClick.AddListener(() => OpenTutorial(captured));
        }
    }

    /// <summary>Spawns the selected Tutorial Player prefab and hides the buttons.</summary>
    private void OpenTutorial(ShowroomItem selected)
    {
        if (currentPlayer != null || selected.tutorialPlayerPrefab == null)
            return; // a player is already open, or nothing to spawn

        // Instantiate the prefab in the world.
        currentPlayer = spawnPoint != null
            ? Instantiate(selected.tutorialPlayerPrefab, spawnPoint.position, spawnPoint.rotation)
            : Instantiate(selected.tutorialPlayerPrefab);

        // Find the "Fermer" button inside the fresh instance and wire it up.
        Button closeButton = FindCloseButton(currentPlayer);
        if (closeButton != null)
            closeButton.onClick.AddListener(CloseTutorial);
        else
            Debug.LogWarning($"[ScreenAppearing] No '{closeButtonName}' button found in {currentPlayer.name}.");

        SetButtonsVisible(false);
    }

    /// <summary>Called by the spawned player's "Fermer" button. Destroys it and restores the menu.</summary>
    private void CloseTutorial()
    {
        if (currentPlayer != null)
        {
            Destroy(currentPlayer);
            currentPlayer = null;
        }

        SetButtonsVisible(true);
    }

    /// <summary>Shows or hides every selection button.</summary>
    private void SetButtonsVisible(bool visible)
    {
        foreach (ShowroomItem item in items)
        {
            if (item.selectionButton != null)
                item.selectionButton.gameObject.SetActive(visible);
        }
    }

    /// <summary>Searches the instantiated prefab for a Button matching closeButtonName.</summary>
    private Button FindCloseButton(GameObject root)
    {
        foreach (Button button in root.GetComponentsInChildren<Button>(true))
        {
            if (button.name == closeButtonName)
                return button;
        }
        return null;
    }
}