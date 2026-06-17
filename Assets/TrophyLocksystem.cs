using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TrophyLocksystem : MonoBehaviour
{
    [Header("Trophy Images")]
    public GameObject stage1Trophy; // Unlocks when Stage 1 has 15 total stars
    public GameObject stage2Trophy; // Unlocks when Stage 2 has 15 total stars
    public GameObject stage3Trophy; // Unlocks when Stage 3 has 15 total stars
    public GameObject stage4Trophy; // Unlocks when Stage 4 has 15 total stars
    public GameObject allStagesTrophy; // Unlocks when all 4 stages have 15 stars each (60 total)

    private AchievementManager achievementManager;
    private bool stage1Unlocked = false;
    private bool stage2Unlocked = false;
    private bool stage3Unlocked = false;
    private bool stage4Unlocked = false;
    private bool allStagesUnlocked = false;

    void Start()
    {
        Debug.Log("[Trophy] 🏆 TrophyLocksystem START - Looking for AchievementManager...");
        achievementManager = FindObjectOfType<AchievementManager>();
        
        if (achievementManager != null)
        {
            Debug.Log("[Trophy] ✅ Found AchievementManager!");
            achievementManager.RefreshAchievements();
        }
        else
        {
            Debug.LogError("[Trophy] ❌ ERROR: AchievementManager NOT FOUND in scene! Add it to the scene first!");
        }
        
        UpdateTrophies();
    }

    void UpdateTrophies()
    {
        // Stage 1: B1-B5 stars (Stage1_Stars to Stage5_Stars)
        int stage1Total = 0;
        stage1Total += PlayerPrefs.GetInt("Stage1_Stars", 0);
        stage1Total += PlayerPrefs.GetInt("Stage2_Stars", 0);
        stage1Total += PlayerPrefs.GetInt("Stage3_Stars", 0);
        stage1Total += PlayerPrefs.GetInt("Stage4_Stars", 0);
        stage1Total += PlayerPrefs.GetInt("Stage5_Stars", 0);

        // Stage 2: B6-B10 stars (Stage6_Stars to Stage10_Stars)
        int stage2Total = 0;
        stage2Total += PlayerPrefs.GetInt("Stage6_Stars", 0);
        stage2Total += PlayerPrefs.GetInt("Stage7_Stars", 0);
        stage2Total += PlayerPrefs.GetInt("Stage8_Stars", 0);
        stage2Total += PlayerPrefs.GetInt("Stage9_Stars", 0);
        stage2Total += PlayerPrefs.GetInt("Stage10_Stars", 0);

        // Stage 3: B11-B15 stars (Stage11_Stars to Stage15_Stars)
        int stage3Total = 0;
        stage3Total += PlayerPrefs.GetInt("Stage11_Stars", 0);
        stage3Total += PlayerPrefs.GetInt("Stage12_Stars", 0);
        stage3Total += PlayerPrefs.GetInt("Stage13_Stars", 0);
        stage3Total += PlayerPrefs.GetInt("Stage14_Stars", 0);
        stage3Total += PlayerPrefs.GetInt("Stage15_Stars", 0);

        // Stage 4: B16-B20 stars (Stage16_Stars to Stage20_Stars)
        int stage4Total = 0;
        stage4Total += PlayerPrefs.GetInt("Stage16_Stars", 0);
        stage4Total += PlayerPrefs.GetInt("Stage17_Stars", 0);
        stage4Total += PlayerPrefs.GetInt("Stage18_Stars", 0);
        stage4Total += PlayerPrefs.GetInt("Stage19_Stars", 0);
        stage4Total += PlayerPrefs.GetInt("Stage20_Stars", 0);

        // STAGE 1 TROPHY & ACHIEVEMENT
        bool stage1ShouldBeUnlocked = stage1Total >= 15;
        if (stage1Trophy != null)
            stage1Trophy.SetActive(stage1ShouldBeUnlocked);
        
        // Trigger achievement unlock if newly completed
        if (stage1ShouldBeUnlocked && !stage1Unlocked)
        {
            stage1Unlocked = true;
            Debug.Log("[TrophyLock] 🏆 Stage 1 unlocked! (15 stars)");
            if (achievementManager != null)
                achievementManager.CheckAndUnlockAchievements();
        }

        // STAGE 2 TROPHY & ACHIEVEMENT
        bool stage2ShouldBeUnlocked = stage2Total >= 15;
        if (stage2Trophy != null)
            stage2Trophy.SetActive(stage2ShouldBeUnlocked);
        
        if (stage2ShouldBeUnlocked && !stage2Unlocked)
        {
            stage2Unlocked = true;
            Debug.Log("[TrophyLock] 🏆 Stage 2 unlocked! (15 stars)");
            if (achievementManager != null)
                achievementManager.CheckAndUnlockAchievements();
        }

        // STAGE 3 TROPHY & ACHIEVEMENT
        bool stage3ShouldBeUnlocked = stage3Total >= 15;
        if (stage3Trophy != null)
            stage3Trophy.SetActive(stage3ShouldBeUnlocked);
        
        if (stage3ShouldBeUnlocked && !stage3Unlocked)
        {
            stage3Unlocked = true;
            Debug.Log("[TrophyLock] 🏆 Stage 3 unlocked! (15 stars)");
            if (achievementManager != null)
                achievementManager.CheckAndUnlockAchievements();
        }

        // STAGE 4 TROPHY & ACHIEVEMENT
        bool stage4ShouldBeUnlocked = stage4Total >= 15;
        if (stage4Trophy != null)
            stage4Trophy.SetActive(stage4ShouldBeUnlocked);
        
        if (stage4ShouldBeUnlocked && !stage4Unlocked)
        {
            stage4Unlocked = true;
            Debug.Log("[TrophyLock] 🏆 Stage 4 unlocked! (15 stars)");
            if (achievementManager != null)
                achievementManager.CheckAndUnlockAchievements();
        }

        // ALL STAGES TROPHY & ACHIEVEMENT - show if all 4 stages have 15 stars (60 total)
        bool allStagesShouldBeUnlocked = stage1Total >= 15 && stage2Total >= 15 && stage3Total >= 15 && stage4Total >= 15;
        if (allStagesTrophy != null)
            allStagesTrophy.SetActive(allStagesShouldBeUnlocked);
        
        if (allStagesShouldBeUnlocked && !allStagesUnlocked)
        {
            allStagesUnlocked = true;
            Debug.Log("[TrophyLock] 🏆 ALL STAGES unlocked! (60 stars total)");
            if (achievementManager != null)
                achievementManager.CheckAndUnlockAchievements();
        }
    }

    /// <summary>
    /// Call this whenever progress is updated (e.g., from level completion)
    /// This will refresh trophies and trigger achievement checks
    /// </summary>
    public void RefreshTrophyStatus()
    {
        Debug.Log("[TrophyLock] 🔄 Refreshing trophy status...");
        UpdateTrophies();
    }
}
