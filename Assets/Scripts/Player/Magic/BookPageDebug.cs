
using UnityEngine;

public class BookPageDebug : MonoBehaviour
{
    [Header("Book Reference")]
    [SerializeField]
    private ReadableBookInteractable book;

    [Header("Debug Display")]
    [SerializeField]
    private bool showDebug = true;

    private int lastPage = -1;
    private bool lastOpen = false;

    private void Awake()
    {
        if (book == null)
            book = GetComponent<ReadableBookInteractable>();
    }

    private void Update()
    {
        if (book == null)
            return;

        // Während einer Animation nicht auswerten.
        if (book.IsAnimating)
            return;

        // Nur bei einer Zustandsänderung loggen.
        if (book.TurnedPages != lastPage ||
            book.IsOpen != lastOpen)
        {
            lastPage = book.TurnedPages;
            lastOpen = book.IsOpen;

            Debug.Log(
                $"[Magic Book] Geöffnet: {book.IsOpen} | " +
                $"TurnedPages: {book.TurnedPages}",
                this
            );
        }
    }

    private void OnGUI()
    {
        if (!showDebug || book == null)
            return;

        GUI.Box(
            new Rect(15, 75, 330, 110),
            "Magic Book Debug"
        );

        GUI.Label(
            new Rect(30, 105, 300, 25),
            $"Book Open: {book.IsOpen}"
        );

        GUI.Label(
            new Rect(30, 130, 300, 25),
            $"Turned Pages: {book.TurnedPages}"
        );

        GUI.Label(
            new Rect(30, 155, 300, 25),
            $"Is Animating: {book.IsAnimating}"
        );
    }
}
