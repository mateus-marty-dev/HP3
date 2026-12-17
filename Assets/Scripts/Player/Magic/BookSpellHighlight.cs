
using UnityEngine;

public class BookSpellHighlight : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PickupInteractable wandPickup;
    [SerializeField] private BookSpellGate spellGate;
    [SerializeField] private Renderer pageGlow;

    [Header("Spell")]
    [SerializeField] private string spellId = "Growth";

    private void Awake()
    {
        if (pageGlow != null)
            pageGlow.enabled = false;
    }

    private void LateUpdate()
    {
        if (pageGlow == null)
            return;

        bool canCast = false;

        if (wandPickup != null &&
            wandPickup.IsHeld &&
            spellGate != null)
        {
            if (spellGate.TryGetVisibleSpell(
                out string visibleSpell))
            {
                canCast = visibleSpell == spellId;
            }
        }

        pageGlow.enabled = canCast;
    }

    private void OnDisable()
    {
        if (pageGlow != null)
            pageGlow.enabled = false;
    }
}
