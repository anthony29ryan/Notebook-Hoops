using System.Collections;
using System.IO;
using UnityEngine;

// Dev-only: if <project>/shots.flag exists, walks through the screens, plays scripted shots and saves PNGs to <project>/Shots.
public class DevShots : MonoBehaviour
{
    const string Key = "notebookHoops.v1";
    Game g;
    string dir;

    IEnumerator Start()
    {
        string root = Directory.GetParent(Application.dataPath).FullName, flag = Path.Combine(root, "shots.flag");
        if (!File.Exists(flag)) yield break;
        File.Delete(flag);
        dir = Path.Combine(root, "Shots"); Directory.CreateDirectory(dir);
        g = Game.I;
        string saved = PlayerPrefs.GetString(Key, ""); // restore real progress afterwards
        yield return Snap("01_title", 1.2f);
        g.Dev(1); yield return Snap("02_levels", 0.5f);
        g.Dev(3 - 1); yield return Snap("03_settings", 0.5f);
        g.Begin(1); yield return Ready();
        yield return Snap("04_level1", 1.2f);

        // swish: first ball is at x=480 and level 1's hoop is static at 480
        g.DevDrag(new Vector2(0, 120)); yield return Snap("05_drag", 0.3f);
        g.DevRelease(); yield return Snap("06_rise", 0.3f); yield return Snap("07_fall", 0.45f);
        yield return Snap("08_swish", 0.5f); Debug.Log("[NH] " + g.DevState);

        // rim hit, then a miss
        yield return Ready(); yield return Shot(47); yield return Snap("09_rim", 0.9f); yield return Snap("10_rim_after", 0.9f); Debug.Log("[NH] " + g.DevState);
        yield return Ready(); yield return Shot(150); yield return Snap("11_miss", 1.3f); Debug.Log("[NH] " + g.DevState);

        foreach (int lvl in new[] { 4, 5, 6 })
        {
            g.Begin(lvl); yield return Ready(); yield return new WaitForSeconds(3.6f);
            g.DevDrag(new Vector2(0, 120)); yield return Snap($"12_level{lvl}_aim", 0.2f);
            g.DevRelease(); yield return Snap($"13_level{lvl}_fly", 0.45f); yield return Snap($"14_level{lvl}_after", 1.2f);
            Debug.Log($"[NH] L{lvl} " + g.DevState);
        }

        g.DevEndless(7, 17, 1); yield return Ready(); yield return Snap("15_endless_streak", 0.6f);
        g.Dev(3); yield return Snap("16_pause", 1.0f);
        g.Dev(4); yield return Snap("17_done", 2.0f);
        g.Dev(5); yield return Snap("18_over", 1.5f);
        g.Dev(6); yield return Snap("19_exit", 1.0f);
        PlayerPrefs.SetString(Key, saved); PlayerPrefs.Save();
        File.WriteAllText(Path.Combine(dir, "done.txt"), "done");
    }

    IEnumerator Ready() { float t = 0; while (!g.DevReady && t < 5) { t += Time.deltaTime; yield return null; } yield return new WaitForSeconds(0.4f); }

    // Aim a level-1 shot to cross the rim `off` px right of the hoop centre (pull y 120 -> ~0.85s to the rim).
    IEnumerator Shot(float off)
    {
        float vx = (g.DevHoopX + off - g.DevBallX) / 0.85f;
        g.DevDrag(new Vector2(-vx / (8.2f * 0.6f), 120)); yield return null;
        g.DevRelease();
    }

    IEnumerator Snap(string n, float wait)
    {
        yield return new WaitForSeconds(wait);
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(dir, n + ".png"));
        yield return null;
    }
}
