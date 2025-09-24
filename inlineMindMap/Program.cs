// A simple, interactive mind map application that runs entirely in the console.
// Features two modes: an edit mode for building the map and an animation mode for viewing it.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

public static class Program
{
    #region Data Structures and State Variables

    // List that holds the text for all nodes. The INDEX of a node is its unique ID.
    static List<string> nodes = new List<string>();

    // List that holds the connections (edges). The index of the outer list corresponds to a source node's ID.
    // The inner list contains the IDs of the destination (child) nodes. This represents a directed graph.
    static List<List<int>> connections = new List<List<int>>();

    // Enum to manage the application's current mode.
    enum Mode { Edit, Animation }
    static Mode currentMode = Mode.Edit;

    // --- State Variables for Edit Mode ---

    // Stores the path of IDs from the root to the current location (breadcrumb).
    static List<int> currentPath = new List<int>();

    // The index of the currently selected item among its siblings.
    static int selectedSiblingIndex = 0;

    // A buffer to store the text the user is typing for a new node.
    static string newNodeBuffer = "";

    #endregion

    #region Main Program Loop

    public static void Main()
    {
        Console.Title = "Mind Map";
        Console.CursorVisible = false; // Hide the blinking cursor
        LoadSampleData();

        while (true)
        {
            if (currentMode == Mode.Edit)
            {
                RunEditMode();
            }
            else
            {
                RunAnimationMode();
            }
        }
    }

    #endregion

    #region Edit Mode

    /// <summary>
    /// Manages the edit mode loop: renders the screen and waits for input.
    /// </summary>
    static void RunEditMode()
    {
        RenderScreen();
        GetUserInput();
    }

    /// <summary>
    /// Clears the console and draws the entire UI for the edit mode based on the current state.
    /// </summary>
    static void RenderScreen()
    {
        Console.Clear();
        Console.WriteLine("--- EDIT MODE (Press CTRL to switch to Animation) ---");

        // 1. Draw the current path (breadcrumb)
        string pathText = "Root";
        foreach (int id in currentPath)
        {
            pathText += $" > {nodes[id]}";
        }
        Console.WriteLine($"\nPath: {pathText}\n");

        // 2. List the siblings at the current level
        int parentId = currentPath.Any() ? currentPath.Last() : -1;
        List<int> siblings = GetChildren(parentId);

        for (int i = 0; i < siblings.Count; i++)
        {
            string prefix = (i == selectedSiblingIndex) ? "> " : "  ";
            Console.WriteLine($"{prefix}[{siblings[i]}] {nodes[siblings[i]]}");
        }

        // 3. Draw the input area for new nodes
        Console.WriteLine($"\n  + {newNodeBuffer}_");
        Console.WriteLine("\nControls: UP/DOWN (Select), RIGHT (Enter), LEFT (Back), ENTER (Add)");
    }

    /// <summary>
    /// Waits for and handles a single key press from the user to navigate or edit the map.
    /// </summary>
    static void GetUserInput()
    {
        ConsoleKeyInfo keyInfo = Console.ReadKey(true);

        // Check for CTRL to switch modes
        if (keyInfo.Modifiers == ConsoleModifiers.Control)
        {
            currentMode = Mode.Animation;
            return;
        }

        int parentId = currentPath.Any() ? currentPath.Last() : -1;
        List<int> siblings = GetChildren(parentId);

        switch (keyInfo.Key)
        {
            case ConsoleKey.UpArrow:
                if (selectedSiblingIndex > 0) selectedSiblingIndex--;
                break;

            case ConsoleKey.DownArrow:
                if (selectedSiblingIndex < siblings.Count - 1) selectedSiblingIndex++;
                break;

            case ConsoleKey.LeftArrow:
                if (currentPath.Any())
                {
                    int lastId = currentPath.Last();
                    currentPath.RemoveAt(currentPath.Count - 1);
                    int newParentId = currentPath.Any() ? currentPath.Last() : -1;
                    // When going back, try to select the node we just came from
                    selectedSiblingIndex = GetChildren(newParentId).IndexOf(lastId);
                }
                break;

            case ConsoleKey.RightArrow:
                if (siblings.Any() && GetChildren(siblings[selectedSiblingIndex]).Any())
                {
                    currentPath.Add(siblings[selectedSiblingIndex]);
                    selectedSiblingIndex = 0; // Reset selection in the new level
                }
                break;

            case ConsoleKey.Enter:
                if (!string.IsNullOrWhiteSpace(newNodeBuffer))
                {
                    AddNode(newNodeBuffer, parentId);
                    newNodeBuffer = "";
                }
                break;

            case ConsoleKey.Backspace:
                if (newNodeBuffer.Length > 0)
                {
                    newNodeBuffer = newNodeBuffer.Substring(0, newNodeBuffer.Length - 1);
                }
                break;

            default:
                if (!char.IsControl(keyInfo.KeyChar))
                {
                    newNodeBuffer += keyInfo.KeyChar;
                }
                break;
        }
    }

    #endregion

    #region Animation Mode

    /// <summary>
    /// Manages the animation loop, cycling through all paths in the mind map.
    /// </summary>
    static void RunAnimationMode()
    {
        Console.Clear();
        Console.WriteLine("--- ANIMATION MODE (Press CTRL to switch to Edit) ---");
        Thread.Sleep(1500);

        List<List<int>> allPaths = GetAllPaths();
        if (!allPaths.Any())
        {
            currentMode = Mode.Edit; // No paths to show, switch back
            return;
        }

        int pathIndex = 0;

        while (currentMode == Mode.Animation)
        {
            // Check for a key press to exit the animation
            if (Console.KeyAvailable)
            {
                ConsoleKeyInfo keyInfo = Console.ReadKey(true);
                if (keyInfo.Modifiers == ConsoleModifiers.Control)
                {
                    currentMode = Mode.Edit;
                    break;
                }
            }

            Console.Clear();
            List<int> path = allPaths[pathIndex];
            for (int i = 0; i < path.Count; i++)
            {
                // Indent based on depth
                Console.WriteLine(new string(' ', i * 2) + nodes[path[i]]);
            }

            pathIndex = (pathIndex + 1) % allPaths.Count; // Move to the next path, looping at the end
            Thread.Sleep(500); // Wait for half a second
        }
    }

    /// <summary>
    /// Finds all possible paths from root nodes to leaf nodes using DFS.
    /// </summary>
    static List<List<int>> GetAllPaths()
    {
        var allPaths = new List<List<int>>();
        var rootNodes = GetChildren(-1); // Get top-level nodes
        foreach (var rootId in rootNodes)
        {
            FindPathsRecursive(rootId, new List<int>(), allPaths);
        }
        return allPaths;
    }

    /// <summary>
    /// A recursive helper function to perform a Depth-First Search (DFS) for path finding.
    /// </summary>
    static void FindPathsRecursive(int currentNodeId, List<int> currentPath, List<List<int>> allPaths)
    {
        currentPath.Add(currentNodeId);
        allPaths.Add(new List<int>(currentPath)); // Add a copy of the path at this stage

        foreach (var childId in GetChildren(currentNodeId))
        {
            FindPathsRecursive(childId, currentPath, allPaths);
        }

        currentPath.RemoveAt(currentPath.Count - 1); // Backtrack for exploring other branches
    }

    #endregion

    #region Helper Methods

    /// <summary>
    /// Adds a new node to the map and connects it to a parent.
    /// </summary>
    /// <param name="text">The text of the new node.</param>
    /// <param name="parentId">The ID of the parent node. Use -1 for a root node.</param>
    /// <returns>The ID of the newly created node.</returns>
    static int AddNode(string text, int parentId = -1)
    {
        nodes.Add(text);
        connections.Add(new List<int>()); // Add a corresponding (empty) connection list
        int newId = nodes.Count - 1;

        if (parentId > -1 && parentId < connections.Count)
        {
            connections[parentId].Add(newId);
        }
        return newId;
    }

    /// <summary>
    /// Gets a list of child IDs for a given parent ID.
    /// </summary>
    /// <param name="parentId">The ID of the parent. Use -1 to get all root nodes.</param>
    /// <returns>A list of child node IDs.</returns>
    static List<int> GetChildren(int parentId)
    {
        if (parentId == -1)
        {
            // Root nodes are nodes that do not appear in any connection list.
            var allChildren = new HashSet<int>(connections.SelectMany(list => list));
            var rootNodes = new List<int>();
            for (int i = 0; i < nodes.Count; i++)
            {
                if (!allChildren.Contains(i))
                {
                    rootNodes.Add(i);
                }
            }
            return rootNodes;
        }

        if (parentId >= 0 && parentId < connections.Count)
        {
            return connections[parentId];
        }

        return new List<int>(); // Return an empty list for invalid IDs
    }

    /// <summary>
    /// Populates the mind map with some initial data for demonstration purposes.
    /// </summary>
    static void LoadSampleData()
    {
        int learning = AddNode("Learning");
        int methods = AddNode("Methods", learning);
        int tools = AddNode("Tools", learning);
        AddNode("Obstacles", learning);

        int reading = AddNode("Reading", methods);
        int practice = AddNode("Practice", methods);
        AddNode("Speed Reading", reading);
        AddNode("Analytical Reading", reading);

        AddNode("Solving Exercises", practice);
        int projects = AddNode("Developing Projects", practice);
        AddNode("Mobile App", projects);

        int digital = AddNode("Digital", tools);
        int internet = AddNode("Internet", digital);
        AddNode("Online Courses", internet);
    }

    #endregion
}