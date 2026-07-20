using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;              // SelectEnterEventArgs / SelectExitEventArgs
using UnityEngine.XR.Interaction.Toolkit.Interactors;  // XRSocketInteractor (XRI 3.x, Unity 6.3)

/// <summary>
/// Activité 1 — "Création d'idée".
///
/// Le joueur doit déposer les bonnes cartes vertes (Solutions) dans les sockets
/// associés à chaque carte rouge (Irritant). Chaque irritant possède 2 sockets
/// et attend ses 2 solutions :
///   Irritant_1 -> Solutions_1, Solutions_2
///   Irritant_2 -> Solutions_3, Solutions_4
///   Irritant_3 -> Solutions_5, Solutions_6
///
/// Le bouton "Valider" reste caché tant que les 6 sockets ne sont pas remplis.
/// À la validation, si la composition est fausse, un message s'affiche
/// ("Ce ne sont pas les bonnes solutions"). Si elle est correcte, l'activité est gagnée.
///
/// -- Configuration dans l'inspecteur --
/// slots : renseigner les 6 sockets. Pour chaque socket, indiquer les cartes vertes
///         acceptées comme bonne réponse (acceptedSolutions).
///   -> Recommandé : pour les 2 sockets d'un même irritant, mettre les MÊMES 2 solutions
///      dans les deux (ex. les 2 sockets d'Irritant_1 acceptent {Solutions_1, Solutions_2}).
///      Comme une carte ne peut être que dans un seul socket, cela impose bien la bonne
///      paire sans forcer l'ordre entre les deux sockets.
///   -> Strict : mettre une seule carte par socket si l'emplacement exact doit compter.
///
/// Câbler le clic du bouton "Valider" (OnClick UI, ou Select/Activate d'un bouton XR)
/// sur la méthode publique ValidateComposition().
/// </summary>
public class Atelier1_Fonction : MonoBehaviour
{
    [System.Serializable]
    public class SocketSlot
    {
        [Tooltip("Le XR Socket Interactor qui reçoit une carte verte (solution).")]
        public XRSocketInteractor socket;

        [Tooltip("Cartes vertes (GameObjects) acceptées comme bonne réponse pour ce socket.")]
        public GameObject[] acceptedSolutions;
    }

    [Header("Sockets (6 au total : 2 par irritant)")]
    [SerializeField] private SocketSlot[] slots = new SocketSlot[6];

    [Header("Bouton de validation")]
    [Tooltip("Objet du bouton Valider. Caché tant que les 6 sockets ne sont pas remplis.")]
    [SerializeField] private GameObject validateButton;

    [Header("Message d'erreur (prefab)")]
    [Tooltip("Prefab du message affiché quand la composition est fausse.")]
    [SerializeField] private GameObject wrongMessagePrefab;
    [Tooltip("(Optionnel) Point d'apparition. Si vide, le prefab garde sa position d'origine.")]
    [SerializeField] private Transform wrongMessageSpawnPoint;
    [Tooltip("Instancier le message comme enfant du point d'apparition.")]
    [SerializeField] private bool parentToSpawnPoint = true;
    [SerializeField] private string wrongMessageContent = "Ce ne sont pas les bonnes solutions";

    [Header("Message de victoire (prefab)")]
    [Tooltip("Prefab du message affiché quand la composition est correcte.")]
    [SerializeField] private GameObject correctMessagePrefab;
    [Tooltip("(Optionnel) Point d'apparition. Si vide, le prefab garde sa position d'origine.")]
    [SerializeField] private Transform correctMessageSpawnPoint;
    [SerializeField] private bool parentToSpawnPointCorrectMessage = true;
    [SerializeField] private string correctMessageContent = "GG WP";

    // Instance courante du message (null si aucun message affiché).
    private GameObject _wrongMessageInstance;
    private GameObject _correctMessageInstance;

    [Header("Événements")]
    [Tooltip("Invoqué quand la composition est correcte (activité gagnée).")]
    public UnityEvent onActivityCompleted;
    [Tooltip("Invoqué quand la composition validée est fausse.")]
    public UnityEvent onWrongComposition;

    private bool _completed;

    // ---------------------------------------------------------------------

    private void OnEnable()
    {
        // On écoute chaque socket : ajout ET retrait d'une carte modifient l'état.
        foreach (var slot in slots)
        {
            if (slot?.socket == null) continue;
            slot.socket.selectEntered.AddListener(OnSocketSelectEntered);
            slot.socket.selectExited.AddListener(OnSocketSelectExited);
        }
    }

    private void OnDisable()
    {
        foreach (var slot in slots)
        {
            if (slot?.socket == null) continue;
            slot.socket.selectEntered.RemoveListener(OnSocketSelectEntered);
            slot.socket.selectExited.RemoveListener(OnSocketSelectExited);
        }
    }

    private void Start()
    {
        if (validateButton != null) validateButton.SetActive(false);
        HideWrongMessage();
    }

    // Les événements XRI ont deux signatures différentes -> deux handlers.
    private void OnSocketSelectEntered(SelectEnterEventArgs args) => RefreshState();
    private void OnSocketSelectExited(SelectExitEventArgs args) => RefreshState();

    // ---------------------------------------------------------------------

    /// <summary>
    /// Met à jour l'affichage du bouton et masque un éventuel message d'erreur
    /// dès que le joueur ajoute ou retire une carte.
    /// </summary>
    private void RefreshState()
    {
        if (_completed) return;

        // Toute modification masque le message d'erreur précédent.
        HideWrongMessage();
        HideCorrectMessage();

        bool allFilled = AreAllSocketsFilled();
        if (validateButton != null) validateButton.SetActive(allFilled);
    }

    private bool AreAllSocketsFilled()
    {
        foreach (var slot in slots)
        {
            if (slot?.socket == null) return false;
            if (!slot.socket.hasSelection) return false;
        }
        return true;
    }

    /// <summary>
    /// À câbler sur le clic du bouton "Valider".
    /// </summary>
    public void ValidateComposition()
    {
        if (_completed) return;
        if (!AreAllSocketsFilled()) return; // sécurité : le bouton ne devrait pas être visible

        if (IsCompositionCorrect())
        {
            _completed = true;
            if (validateButton != null) validateButton.SetActive(false);
            HideWrongMessage();
            onActivityCompleted?.Invoke();
            ShowCongratulationMessage();
            Debug.Log("ca marche !");
        }
        else
        {
            ShowWrongMessage();
            onWrongComposition?.Invoke();
        }
    }

    private bool IsCompositionCorrect()
    {
        foreach (var slot in slots)
        {
            GameObject placed = GetPlacedCard(slot.socket);
            if (placed == null) return false;
            if (!IsAccepted(placed, slot.acceptedSolutions)) return false;
        }
        return true;
    }

    /// <summary>Retourne le GameObject de la carte actuellement dans le socket (ou null).</summary>
    private GameObject GetPlacedCard(XRSocketInteractor socket)
    {
        if (socket == null || !socket.hasSelection) return null;

        // Un socket ne tient qu'une seule interactable par défaut.
        var selected = socket.interactablesSelected[0];
        return selected.transform.gameObject;
    }

    private static bool IsAccepted(GameObject card, GameObject[] accepted)
    {
        if (accepted == null) return false;
        foreach (var g in accepted)
            if (g == card) return true;
        return false;
    }

    // ---------------------------------------------------------------------


    private void ShowCongratulationMessage()
    {
        if (correctMessagePrefab == null) return;

        if (_correctMessageInstance != null) return;

        if(correctMessageSpawnPoint != null)
        {
            _correctMessageInstance = Instantiate(
                correctMessagePrefab,
                correctMessageSpawnPoint.position,
                correctMessageSpawnPoint.rotation,
                parentToSpawnPointCorrectMessage ? correctMessageSpawnPoint : null);
        }
        else
        {
            _correctMessageInstance = Instantiate(correctMessagePrefab);
        }
        //var text = _correctMessageInstance.GetComponentInChildren<TMP_Text>();
        //if (text != null) text.text = correctMessageContent;
    }

    private void ShowWrongMessage()
    {
        if (wrongMessagePrefab == null) return;

        // Évite les doublons : un seul message affiché à la fois.
        if (_wrongMessageInstance != null) return;

        if (wrongMessageSpawnPoint != null)
        {
            _wrongMessageInstance = Instantiate(
                wrongMessagePrefab,
                wrongMessageSpawnPoint.position,
                wrongMessageSpawnPoint.rotation,
                parentToSpawnPoint ? wrongMessageSpawnPoint : null);
        }
        else
        {
            _wrongMessageInstance = Instantiate(wrongMessagePrefab);
        }

        // Renseigne le texte si le prefab contient un champ TMP.
        //var text = _wrongMessageInstance.GetComponentInChildren<TMP_Text>();
        //if (text != null) text.text = wrongMessageContent;
    }

    private void HideWrongMessage()
    {
        if (_wrongMessageInstance == null) return;

        Destroy(_wrongMessageInstance);
        _wrongMessageInstance = null;
    }

    private void HideCorrectMessage()
    {
        if (_correctMessageInstance == null) return;

        Destroy(_correctMessageInstance);
        _correctMessageInstance = null;
    }
}