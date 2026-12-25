using UnityEngine;
using TMPro;

public class TouchHintUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ProbeController probe;
    [SerializeField] private TextMeshProUGUI hintText;
    [SerializeField] private TextMeshProUGUI statusBadgeText;

    [Header("Colors")]
    [SerializeField] private Color idleColor = new Color(0.65f, 0.78f, 0.90f, 0.8f);
    [SerializeField] private Color readyColor = new Color(0.20f, 0.88f, 1.0f, 1.0f);
    [SerializeField] private Color tetheredColor = new Color(1.0f, 0.91f, 0.40f, 1.0f);

    void Update()
    {
        if (probe == null || hintText == null) return;

        if (probe.IsTethered)
        {
            hintText.text = "RELEASE TO SLING";
            hintText.color = tetheredColor;

            if (statusBadgeText != null)
            {
                statusBadgeText.text = "ORBIT LOCKED";
                statusBadgeText.color = tetheredColor;
            }
        }
        else if (probe.HasPlanetInRange)
        {
            hintText.text = "HOLD TO ORBIT";
            hintText.color = readyColor;

            if (statusBadgeText != null)
            {
                statusBadgeText.text = "IN GRAVITY RANGE";
                statusBadgeText.color = readyColor;
            }
        }
        else
        {
            hintText.text = "DRIFTING...";
            hintText.color = idleColor;

            if (statusBadgeText != null)
            {
                statusBadgeText.text = "FREE FLIGHT";
                statusBadgeText.color = idleColor;
            }
        }
    }
}