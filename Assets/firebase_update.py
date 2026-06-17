#!/usr/bin/env python3
"""
Firebase Integration Script for Unity Level Scripts
Automatically updates all level scripts to support Firebase with offline fallback
"""

import os
import re

# Define all level files and their configurations
LEVEL_FILES = {
    "lvl3mech.cs": {"level_id": "lvl3", "key_prefix": "LeaderboardName_Lvl3_", "time_prefix": "LeaderboardTime_Lvl3_"},
    "lvl4mech.cs": {"level_id": "lvl4", "key_prefix": "LeaderboardName_Lvl4_", "time_prefix": "LeaderboardTime_Lvl4_"},
    "lvl5mech.cs": {"level_id": "lvl5", "key_prefix": "LeaderboardName_Lvl5_", "time_prefix": "LeaderboardTime_Lvl5_"},
    "lvl6mech.cs": {"level_id": "lvl6", "key_prefix": "LeaderboardName_Lvl6_", "time_prefix": "LeaderboardTime_Lvl6_"},
    "lvl7mech.cs": {"level_id": "lvl7", "key_prefix": "LeaderboardName_Lvl7_", "time_prefix": "LeaderboardTime_Lvl7_"},
    "lvl8mech.cs": {"level_id": "lvl8", "key_prefix": "LeaderboardName_Lvl8_", "time_prefix": "LeaderboardTime_Lvl8_"},
    "lvl9mech.cs": {"level_id": "lvl9", "key_prefix": "LeaderboardName_Lvl9_", "time_prefix": "LeaderboardTime_Lvl9_"},
    "lvl11mech.cs": {"level_id": "lvl11", "key_prefix": "Leaderboard_Name_Lvl11_", "time_prefix": "Leaderboard_Time_Lvl11_"},
    "lvl12mech.cs": {"level_id": "lvl12", "key_prefix": "Leaderboard_Name_Lvl12_", "time_prefix": "Leaderboard_Time_Lvl12_"},
    "lvl13mech.cs": {"level_id": "lvl13", "key_prefix": "Leaderboard_Name_Lvl13_", "time_prefix": "Leaderboard_Time_Lvl13_"},
    "lvl14.cs": {"level_id": "lvl14", "key_prefix": "Leaderboard_Name_Lvl14_", "time_prefix": "Leaderboard_Time_Lvl14_"},
    "boss game mecha.cs": {"level_id": "boss1", "key_prefix": "LeaderboardName_Boss_", "time_prefix": "LeaderboardTime_Boss_"},
    "boss2.cs": {"level_id": "boss2", "key_prefix": "LeaderboardName_Boss2_", "time_prefix": "LeaderboardTime_Boss2_"},
}

BASE_PATH = r"c:\Users\marven\Desktop\Battlemath Test code\Assets"

def add_firebase_imports(content):
    """Add Firebase using statements if not present"""
    if "using Firebase.Database;" in content:
        return content
    
    # Find the last using statement
    last_using = content.rfind("using ")
    if last_using == -1:
        return content
    
    # Find the end of that line
    end_of_line = content.find("\n", last_using)
    if end_of_line == -1:
        end_of_line = len(content)
    
    # Insert the Firebase import
    return content[:end_of_line] + "\nusing Firebase.Database;" + content[end_of_line:]

def add_firebase_fields(content, level_id):
    """Add Firebase manager fields"""
    if "private FirebaseManager firebaseManager;" in content:
        return content  # Already added
    
    # Find the LeaderboardTimeKey const
    match = re.search(r'(    private const string LeaderboardTimeKey = .*?;)', content, re.DOTALL)
    if not match:
        return content
    
    replacement = match.group(1) + f'''\n    private const string LevelId = "{level_id}";\n\n    private FirebaseManager firebaseManager;
    private FirebaseLeaderboardHelper leaderboardHelper;
    private FirebaseOfflineSyncManager offlineSyncManager;'''
    
    content = content.replace(match.group(1), replacement)
    return content

def update_start_method(content):
    """Update Start() method to initialize Firebase"""
    pattern = r'(\s+)void Start\(\)\s*\{(\s+)playerAttackCamera\.gameObject\.SetActive\(false\);'
    replacement = r'''\1void Start()
    {
        // Initialize Firebase managers
        firebaseManager = FirebaseManager.Instance;
        offlineSyncManager = FirebaseOfflineSyncManager.Instance;
        
        if (leaderboardHelper == null)
            leaderboardHelper = gameObject.AddComponent<FirebaseLeaderboardHelper>();

        \2playerAttackCamera.gameObject.SetActive(false);'''
    
    return re.sub(pattern, replacement, content)

def update_load_leaderboard(content, level_id):
    """Replace LoadLeaderboard method"""
    new_method = f'''    void LoadLeaderboard()
    {{
        if (leaderboardHelper == null)
            return;

        // Try to load from Firebase first (will fallback to local if offline)
        leaderboardHelper.GetLeaderboard(LevelId, (leaderboardEntries) =>
        {{
            DisplayLeaderboard(leaderboardEntries);
        }});
    }}

    private void DisplayLeaderboard(List<FirebaseLeaderboardHelper.LeaderboardEntry> leaderboardEntries)
    {{
        for (int i = 0; i < 10; i++)
        {{
            if (txtNames[i] != null)
                txtNames[i].text = i < leaderboardEntries.Count ? leaderboardEntries[i].playerName : "---";
            if (txtTimes[i] != null)
                txtTimes[i].text = i < leaderboardEntries.Count ? SecondsToHHMMSS(leaderboardEntries[i].time) : "---";
        }}
    }}'''
    
    # Find and replace LoadLeaderboard method
    pattern = r'    void LoadLeaderboard\(\)[\s\S]*?    \}'
    match = re.search(pattern, content)
    if match:
        content = content[:match.start()] + new_method + content[match.end():]
    
    return content

def update_update_leaderboard(content, level_id):
    """Replace UpdateLeaderboard method"""
    new_method = f'''    void UpdateLeaderboard(string playerName, float totalTime)
    {{
        if (leaderboardHelper == null)
        {{
            Debug.LogWarning("[{level_id}] Leaderboard helper not initialized!");
            return;
        }}

        // Submit score to Firebase/Local storage
        // Will automatically sync to Firebase when online or queue for sync when offline
        leaderboardHelper.SubmitScore(LevelId, playerName, totalTime, (success, rank) =>
        {{
            if (success)
            {{
                Debug.Log($"[{level_id}] ✓ Score saved! {{playerName}} ranked #{{rank}}");
                
                // If offline, queue it for sync
                if (!firebaseManager.IsOnline)
                {{
                    offlineSyncManager.QueueScore(LevelId, playerName, totalTime);
                    Debug.Log($"[{level_id}] ℹ Offline - score queued for sync");
                }}
            }}

            // Reload leaderboard display
            LoadLeaderboard();
        }});
    }}'''
    
    # Find and replace UpdateLeaderboard method (more complex)
    pattern = r'    void UpdateLeaderboard\(string playerName, float totalTime\)[\s\S]*?(?=\n    (void|private string|void PlaySFX))'
    match = re.search(pattern, content)
    if match:
        content = content[:match.start()] + new_method + "\n\n" + content[match.end():]
    
    return content

def update_reset_leaderboard(content, level_id):
    """Replace ResetLeaderboard method"""
    new_method = f'''    void ResetLeaderboard()
    {{
        if (leaderboardHelper == null)
            return;

        // Clear from Firebase
        leaderboardHelper.ClearLeaderboard(LevelId);

        // Clear UI
        for (int i = 0; i < 10; i++)
        {{
            if (txtNames[i] != null)
                txtNames[i].text = "---";
            if (txtTimes[i] != null)
                txtTimes[i].text = "---";
        }}

        Debug.Log("[{level_id}] ✓ Leaderboard reset!");
    }}'''
    
    # Find and replace ResetLeaderboard method
    pattern = r'    void ResetLeaderboard\(\)[\s\S]*?    \}(?=\s*\n\s*(void PlaySFX|IEnumerator))'
    match = re.search(pattern, content)
    if match:
        content = content[:match.start()] + new_method + content[match.end():]
    
    return content

def process_file(filename, config):
    """Process a single level file"""
    filepath = os.path.join(BASE_PATH, filename)
    
    if not os.path.exists(filepath):
        print(f"❌ File not found: {filename}")
        return False
    
    try:
        with open(filepath, 'r', encoding='utf-8') as f:
            content = f.read()
        
        # Apply all transformations
        content = add_firebase_imports(content)
        content = add_firebase_fields(content, config["level_id"])
        content = update_start_method(content)
        content = update_load_leaderboard(content, config["level_id"])
        content = update_update_leaderboard(content, config["level_id"])
        content = update_reset_leaderboard(content, config["level_id"])
        
        # Write back
        with open(filepath, 'w', encoding='utf-8') as f:
            f.write(content)
        
        print(f"✓ Updated: {filename}")
        return True
    except Exception as e:
        print(f"✗ Error processing {filename}: {str(e)}")
        return False

def main():
    """Main function"""
    print("Firebase Integration Script")
    print("=" * 50)
    
    success_count = 0
    for filename, config in LEVEL_FILES.items():
        if process_file(filename, config):
            success_count += 1
    
    print("=" * 50)
    print(f"✓ Successfully updated {success_count}/{len(LEVEL_FILES)} files")

if __name__ == "__main__":
    main()
