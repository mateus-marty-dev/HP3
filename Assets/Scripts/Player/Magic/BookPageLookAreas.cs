
using UnityEngine;

public class BookPageLookAreas : MonoBehaviour
{
    [Header("Book Reference")]
    [SerializeField]
    private ReadableBookInteractable book;

    [Header("Page Look Areas")]
    [SerializeField]
    private Collider leftPageCollider;

    [SerializeField]
    private Collider rightPageCollider;

    private void Awake()
    {
        // Buch automatisch finden, falls nicht zugewiesen.
        if (book == null)
            book = GetComponent<ReadableBookInteractable>();

        // Zu Beginn beide Bereiche deaktivieren.
        SetLookAreas(false);
    }

    private void LateUpdate()
    {
        if (book == null)
        {
            SetLookAreas(false);
            return;
        }

        // Nur aktiv, wenn das Buch:
        // - geöffnet ist
        // - nicht animiert wird
        // - richtig liegt und lesbar ist
        bool shouldBeActive =
            book.IsOpen &&
            !book.IsAnimating &&
            book.CanRead;

        SetLookAreas(shouldBeActive);
    }

    private void SetLookAreas(bool active)
    {
        if (leftPageCollider != null &&
            leftPageCollider.enabled != active)
        {
            leftPageCollider.enabled = active;
        }

        if (rightPageCollider != null &&
            rightPageCollider.enabled != active)
        {
            rightPageCollider.enabled = active;
        }
    }

    private void OnDisable()
    {
        SetLookAreas(false);
    }
}
