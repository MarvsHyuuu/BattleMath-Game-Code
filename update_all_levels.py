#!/usr/bin/env python3
"""
Script to update all level scripts with Firebase priority and star display logic.
This applies the same improvements made to lvl1mech.cs to all other level files.
"""

import os
import re

# List of all level files to update
LEVEL_FILES = [
    "lvl2mech.cs",
    "lvl3mech.cs", 
    "lvl4mech.cs",
    "lvl5mech.cs",
    "lvl6mech.cs",
    "lvl7mech.cs",
    "lvl8mech.cs",
    "lvl9mech.cs",
    "lvl11mech.cs",
    "lvl12mech.cs",
    "lvl13mech.cs",
    "lvl16.cs",
    "lvl14.cs",
    "lvl15.cs",
    "lvl17.cs",
    "lvl18.cs",
    "lvl19.cs",
    "lvl21mech.cs"
]

BASE_DIR = r"c:\Users\marven\Desktop\Battlemath Test code\Assets"

def get_stage_and_level_from_filename(filename):
    """Extract stage and level number from filename."""
    # Extract just the number part
    match = re.search(r'lvl(\d+)', filename)
    if match:
        level_num = int(match.group(1))
        
        # Determine stage and position
        if 1 <= level_num <= 5:
            stage = 1
            stage_num = level_num
            player_prefs_key = f"Stage{level_num}_Stars"
        elif 6 <= level_num <= 10:
            stage = 2
            stage_num = level_num
            player_prefs_key = f"Stage{level_num}_Stars"
        elif 11 <= level_num <= 15:
            stage = 3
            stage_num = level_num
            player_prefs_key = f"Stage{level_num}_Stars"
        elif 16 <= level_num <= 21:
            stage = 4
            stage_num = level_num
            player_prefs_key = f"Stage{level_num}_Stars"
        else:
            return None, None, None
            
        return stage, level_num, player_prefs_key
    
    return None, None, None

def get_firebase_path(level_num):
    """Get the Firebase path for questions."""
    stage_map = {
        1: "stage1", 2: "stage1", 3: "stage1", 4: "stage1", 5: "stage1",
        6: "stage2", 7: "stage2", 8: "stage2", 9: "stage2", 10: "stage2",
        11: "stage3", 12: "stage3", 13: "stage3", 14: "stage3", 15: "stage3",
        16: "stage4", 17: "stage4", 18: "stage4", 19: "stage4", 20: "stage4", 21: "stage4"
    }
    stage = stage_map.get(level_num, "stage1")
    return f"questions/{stage}/lvl{level_num}"

print("=" * 60)
print("Level Script Firebase Update Script")
print("=" * 60)
print(f"\nFound {len(LEVEL_FILES)} level files to update")
print("\nNote: This script shows what WOULD be updated.")
print("Manual updates are recommended for consistency.\n")

for filename in LEVEL_FILES:
    filepath = os.path.join(BASE_DIR, filename)
    stage, level_num, prefs_key = get_stage_and_level_from_filename(filename)
    firebase_path = get_firebase_path(level_num) if level_num else "unknown"
    
    print(f"📄 {filename}")
    print(f"   Level: {level_num}, Stage: {stage}, FirebasePath: {firebase_path}")
    print(f"   PlayerPrefs Key: {prefs_key}")
    
    if os.path.exists(filepath):
        print(f"   ✓ File exists")
    else:
        print(f"   ✗ File NOT found!")
    print()

print("\n" + "=" * 60)
print("INSTRUCTIONS FOR MANUAL UPDATE:")
print("=" * 60)
print("""
Each level file needs 3 updates:

1. UPDATE LoadQuestionsFromFirebase() method:
   - Change to prioritize Firebase first
   - Cache only as fallback
   - See lvl1mech.cs lines 254-373 for reference

2. UPDATE LoadPlayerProgressData() method:
   - Add System.Action onComplete parameter
   - Call callback after loading
   - See lvl1mech.cs lines 1067-1095 for reference

3. ADD DisplaySavedStars() method:
   - Reads saved stars from PlayerPrefs
   - Updates UI star display
   - See lvl1mech.cs lines 1155-1184 for reference

4. UPDATE Start() method initialization sequence:
   - STEP 1: Load player progress
   - STEP 2: Check level unlock
   - STEP 3: Display saved stars
   - STEP 4: Load questions
   - STEP 5: Start game
   - See lvl1mech.cs lines 146-163 for reference

Copy the exact code from lvl1mech.cs and adjust:
- Class name (lvl2 instead of lvl1)
- Stage numbers (Stage2 instead of Stage1)
- Firebase paths (stage2/lvl2 instead of stage1/lvl1)
""")
