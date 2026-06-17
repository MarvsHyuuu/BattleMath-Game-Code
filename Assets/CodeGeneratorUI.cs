using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Editor window for generating and managing teacher invite codes
/// Open: Window > BattleMath > Teacher Code Generator
/// </summary>
#if UNITY_EDITOR
public class CodeGeneratorUI : EditorWindow
{
    private Vector2 scrollPosition = Vector2.zero;
    private List<TeacherCodeData> activeCodes = new List<TeacherCodeData>();
    private List<TeacherCodeData> usedCodes = new List<TeacherCodeData>();
    private string statusMessage = "";
    private bool isLoading = false;
    private float refreshTime = 0f;

    [MenuItem("Window/BattleMath/Teacher Code Generator")]
    public static void ShowWindow()
    {
        GetWindow<CodeGeneratorUI>("Teacher Codes");
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("TEACHER INVITE CODE GENERATOR", EditorStyles.boldLabel);
        EditorGUILayout.Space(10);

        // Controls
        EditorGUILayout.BeginHorizontal();
        
        if (GUILayout.Button("Generate New Code", GUILayout.Height(40)))
        {
            GenerateNewCode();
        }
        
        if (GUILayout.Button("Refresh", GUILayout.Height(40)))
        {
            LoadAllCodes();
        }

        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(10);

        // Status message
        if (!string.IsNullOrEmpty(statusMessage))
        {
            EditorGUILayout.HelpBox(statusMessage, MessageType.Info);
            EditorGUILayout.Space(5);
        }

        // Loading indicator
        if (isLoading)
        {
            EditorGUILayout.HelpBox("Loading codes from Firebase...", MessageType.Warning);
            Repaint();
            return;
        }

        EditorGUILayout.LabelField($"Total Codes: {activeCodes.Count + usedCodes.Count} | Active: {activeCodes.Count} | Used: {usedCodes.Count}", EditorStyles.helpBox);
        EditorGUILayout.Space(10);

        // Active Codes Section
        EditorGUILayout.LabelField("ACTIVE CODES (Ready to use)", EditorStyles.boldLabel);
        EditorGUILayout.Space(5);

        if (activeCodes.Count == 0)
        {
            EditorGUILayout.HelpBox("No active codes. Click 'Generate New Code' to create one.", MessageType.Info);
        }
        else
        {
            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition, GUILayout.Height(150));

            foreach (var code in activeCodes)
            {
                DrawCodeRow(code, isActive: true);
            }

            EditorGUILayout.EndScrollView();
        }

        EditorGUILayout.Space(15);

        // Used Codes Section
        EditorGUILayout.LabelField("USED CODES (Already assigned)", EditorStyles.boldLabel);
        EditorGUILayout.Space(5);

        if (usedCodes.Count == 0)
        {
            EditorGUILayout.HelpBox("No used codes yet.", MessageType.Info);
        }
        else
        {
            foreach (var code in usedCodes)
            {
                DrawUsedCodeRow(code);
            }
        }

        EditorGUILayout.Space(20);

        // Instructions
        EditorGUILayout.LabelField("Instructions", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "1. Click 'Generate New Code' to create teacher invite codes\n" +
            "2. Click [Copy] to copy code to clipboard\n" +
            "3. Send codes to teachers via email\n" +
            "4. Teachers enter code during signup\n" +
            "5. Click [X] to deactivate a code before it's used",
            MessageType.None
        );
    }

    private void DrawCodeRow(TeacherCodeData code, bool isActive)
    {
        EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
        
        EditorGUILayout.LabelField(code.code, EditorStyles.boldLabel, GUILayout.Width(150));
        EditorGUILayout.Space(10);
        
        if (GUILayout.Button("Copy", GUILayout.Width(60)))
        {
            EditorGUIUtility.systemCopyBuffer = code.code;
            statusMessage = $"✓ Copied: {code.code}";
        }

        if (isActive && GUILayout.Button("X", GUILayout.Width(30)))
        {
            if (EditorUtility.DisplayDialog("Deactivate Code", $"Deactivate {code.code}?", "Yes", "Cancel"))
            {
                DeactivateCode(code.code);
            }
        }

        EditorGUILayout.EndHorizontal();
    }

    private void DrawUsedCodeRow(TeacherCodeData code)
    {
        EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
        
        EditorGUILayout.LabelField(code.code, EditorStyles.boldLabel, GUILayout.Width(150));
        EditorGUILayout.LabelField($"Used by: {code.usedBy}", GUILayout.Width(200));
        
        EditorGUILayout.EndHorizontal();
    }

    private void GenerateNewCode()
    {
        isLoading = true;
        statusMessage = "Generating code...";

        // Ensure service exists
        if (TeacherCodeService.Instance == null)
        {
            CreateTeacherCodeService();
        }

        TeacherCodeService.Instance.CreateNewCode(null, (success, code) =>
        {
            isLoading = false;
            if (success)
            {
                statusMessage = $"✓ Created: {code}";
                LoadAllCodes();
            }
            else
            {
                statusMessage = $"✗ Error: {code}";
            }
            Repaint();
        });
    }

    private void DeactivateCode(string code)
    {
        isLoading = true;
        statusMessage = "Deactivating...";

        TeacherCodeService.Instance.DeactivateCode(code, (success) =>
        {
            isLoading = false;
            if (success)
            {
                statusMessage = $"✓ Deactivated: {code}";
                LoadAllCodes();
            }
            else
            {
                statusMessage = $"✗ Error deactivating code";
            }
            Repaint();
        });
    }

    private void LoadAllCodes()
    {
        isLoading = true;
        statusMessage = "Loading codes...";

        if (TeacherCodeService.Instance == null)
        {
            CreateTeacherCodeService();
        }

        TeacherCodeService.Instance.GetAllActiveCodes((codes) =>
        {
            activeCodes.Clear();
            usedCodes.Clear();

            foreach (var code in codes)
            {
                if (code.IsUsed)
                    usedCodes.Add(code);
                else
                    activeCodes.Add(code);
            }

            isLoading = false;
            statusMessage = $"✓ Loaded {codes.Count} codes";
            Repaint();
        });
    }

    private void CreateTeacherCodeService()
    {
        GameObject go = new GameObject("TeacherCodeService");
        go.AddComponent<TeacherCodeService>();
        Debug.Log("[CodeGeneratorUI] Created TeacherCodeService instance");
    }

    private void OnFocus()
    {
        if (Time.time - refreshTime > 5f)
        {
            LoadAllCodes();
            refreshTime = Time.time;
        }
    }
}
#endif
