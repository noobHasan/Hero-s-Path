using UnityEngine;
using TMPro;

public class TreasureUI : MonoBehaviour
{
    public TextMeshProUGUI treasureText;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    System.Collections.IEnumerator Start()
    {
        yield return null;      // wait until TreasureManager has spawned everything
        treasureText.text = "Treasures: " + TreasureManager.instance.collectedTreasures + " / " + TreasureManager.instance.totalTreasure;
    }

    public void UpdateTreasureText(int collected, int total)
    {
        treasureText.text = "Treasures: " + collected + " / " + total;

        if( collected >= total)
        {
            treasureText.color = Color.green;
            GameManager.instance.WinGame();
        }
    }
}
