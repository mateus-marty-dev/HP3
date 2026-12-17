
using System;
using UnityEngine;

public class BookSpellGate : MonoBehaviour
{
    public enum PageSide
    {
        Left,
        Right
    }

    [Serializable]
    public class SpellPage
    {
        public string spellId;
        public int turnedPages;
        public PageSide side;
    }

    [Header("References")]
    [SerializeField] private ReadableBookInteractable book;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Collider leftPageCollider;
    [SerializeField] private Collider rightPageCollider;

    [Header("Settings")]
    [SerializeField] private float lookDistance = 3f;

    [Header("Spell Pages")]
    [SerializeField] private SpellPage[] spells;

    public bool TryGetVisibleSpell(out string spellId)
    {
        spellId = null;

        if (book == null || playerCamera == null)
            return false;

        if (!book.IsOpen || book.IsAnimating || !book.CanRead)
            return false;

        Ray ray = new Ray(
            playerCamera.transform.position,
            playerCamera.transform.forward
        );

        RaycastHit[] hits = Physics.RaycastAll(
            ray,
            lookDistance,
            ~0,
            QueryTriggerInteraction.Collide
        );

        Array.Sort(hits, (a, b) =>
            a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            Collider col = hit.collider;

            // Auf eine der beiden Buchhälften geschaut?
            if (col == leftPageCollider ||
                col == rightPageCollider)
            {
                PageSide side = col == leftPageCollider
                    ? PageSide.Left
                    : PageSide.Right;

                if (spells == null)
                    return false;

                foreach (SpellPage spell in spells)
                {
                    if (spell.turnedPages == book.TurnedPages &&
                        spell.side == side &&
                        !string.IsNullOrEmpty(spell.spellId))
                    {
                        spellId = spell.spellId;
                        return true;
                    }
                }

                return false;
            }

            // Eigenen Zauberstab und Player ignorieren.
            if (col.transform.IsChildOf(transform))
                continue;

            if (col.transform.IsChildOf(
                playerCamera.transform.root))
                continue;

            // Andere Collider des Buches ignorieren.
            if (col.transform.IsChildOf(book.transform))
                continue;

            // Andere Trigger ignorieren.
            if (col.isTrigger)
                continue;

            // Ein anderes Objekt verdeckt das Buch.
            return false;
        }

        return false;
    }
}
