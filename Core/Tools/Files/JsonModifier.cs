using Serilog; // For IEnumerable
using System.Text.Json;
using System.Text.Json.Nodes; // 用于 JsonNode, JsonObject, JsonArray, JsonValue

/// <summary>
/// A utility class to read and modify values in a JSON file based on a key path.
/// </summary>
public class JsonModifier
{
    private readonly string _jsonFilePath;
    private readonly JsonSerializerOptions _serializerOptions;
    private readonly JsonDocumentOptions _readOptions; // <-- 添加一个字段来存储读取选项

    /// <summary>
    /// Initializes a new instance of the JsonModifier class.
    /// </summary>
    /// <param name="jsonFilePath">The full or relative path to the JSON file.</param>
    public JsonModifier(string jsonFilePath)
    {
        if (string.IsNullOrWhiteSpace(jsonFilePath))
        {
            throw new ArgumentException("File path cannot be null or whitespace.", nameof(jsonFilePath));
        }

        _jsonFilePath = jsonFilePath;

        _serializerOptions = new JsonSerializerOptions
        {
            WriteIndented = true // 输出带缩进的 JSON
        };

        // --- 配置读取选项，允许注释 ---
        _readOptions = new JsonDocumentOptions
        {
            CommentHandling = JsonCommentHandling.Skip, // <-- 设置为 Skip 来忽略注释
            AllowTrailingCommas = true // <-- 可选：如果你希望也允许末尾逗号，可以设置这个
        };
    }

    /// <summary>
    /// Reads the content of the JSON file and parses it into a JsonNode structure.
    /// </summary>
    /// <returns>The root JsonNode of the JSON, or null if reading/parsing fails or file not found.</returns>
    private JsonNode? ReadJsonFile()
    {
        if (!File.Exists(_jsonFilePath))
        {
            Log.Error($"Error: JSON file not found at {_jsonFilePath}");
            return null;
        }

        try
        {
            // TODO: Consider file locking for concurrent access in a real application.
            string jsonString = File.ReadAllText(_jsonFilePath);
            return JsonNode.Parse(jsonString, nodeOptions: null, documentOptions: _readOptions);
        }
        catch (JsonException ex)
        {
            Log.Error($"Error parsing JSON file '{_jsonFilePath}': {ex.Message}");
            return null;
        }
        catch (IOException ex)
        {
            Log.Error($"Error reading JSON file '{_jsonFilePath}': {ex.Message}");
            return null;
        }
    }

    public void Logggg()
    {
        Log.Error($"测试");
    }

    /// <summary>
    /// Writes the modified JsonNode structure back to the JSON file.
    /// </summary>
    /// <param name="rootNode">The modified root JsonNode to write.</param>
    /// <returns>True if writing was successful, false otherwise.</returns>
    private bool WriteJsonFile(JsonNode rootNode)
    {
        try
        {
            // TODO: Consider file locking for concurrent access and atomicity.
            string jsonString = rootNode.ToJsonString(_serializerOptions);
            File.WriteAllText(_jsonFilePath, jsonString);
            return true;
        }
        catch (IOException ex)
        {
            Log.Error($"Error writing to JSON file '{_jsonFilePath}': {ex.Message}");
            return false;
        }
        catch (JsonException ex)
        {
            Log.Error($"Error serializing JSON for '{_jsonFilePath}': {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Gets the JsonNode at the specified colon-separated key path.
    /// Handles navigation through objects (:) and arrays (integer index).
    /// </summary>
    /// <param name="keyPath">The colon-separated key path (e.g., "Settings:Database:ConnectionString", "Items:0:Name").</param>
    /// <returns>The JsonNode at the path, or null if the path is invalid or a segment is null/missing.</returns>
    public JsonNode? GetNode(string keyPath, in JsonNode root)
    {
        if (string.IsNullOrWhiteSpace(keyPath))
        {
            Log.Error("Key path cannot be null or whitespace.");
            return null;
        }

        if (root == null)
        {
            return null; // Reading failed or file not found
        }

        JsonNode? current = root; // Start traversal from the root
        string[] pathSegments = keyPath.Split(':');

        for (int i = 0; i < pathSegments.Length; i++)
        {
            string segment = pathSegments[i];

            if (current == null)
            {
                // Previous navigation step resulted in a null node, cannot proceed
                // e.g., trying to access "Key" on {"Obj": null} with path "Obj:Key"
                Log.Error($"Error: Cannot navigate into a null node at path segment '{segment}' (full path: '{string.Join(":", pathSegments, 0, i)}').");
                return null;
            }

            if (current is JsonObject obj)
            {
                // Current node is an object, try to get property by segment name
                current = obj[segment];
                // 'current' is now the node at obj["segment"], could be null if key not found or value is JSON null
            }
            else if (current is JsonArray arr)
            {
                // Current node is an array, try to get element by index
                if (int.TryParse(segment, out int index) && index >= 0 && index < arr.Count)
                {
                    current = arr[index]; // 'current' is now the node at arr[index], could be null if element is JSON null
                }
                else
                {
                    // Segment is not a valid integer index for an array
                    Log.Error($"Error: Invalid array index segment '{segment}' at path '{string.Join(":", pathSegments, 0, i)}'. Expected a non-negative integer index.");
                    return null; // Invalid index
                }
            }
            else
            {
                // Current node is a value (JsonValue), but it's not the last segment
                // Cannot navigate deeper into a value node
                if (i < pathSegments.Length - 1)
                {
                    Log.Error($"Error: Path segment '{segment}' attempts to navigate into a value node at path '{string.Join(":", pathSegments, 0, i)}'.");
                    return null;
                }
                // If it's the last segment and it's a value, 'current' is the target node (a JsonValue). Loop ends.
            }
        }

        // After the loop, 'current' is the node at the specified keyPath, or null if navigation failed
        return current;
    }

    /// <summary>
    /// Gets the value at the specified key path and converts it to the specified type.
    /// Mimics IConfiguration's GetValue<T> behavior (returns default(T) for missing/null paths/values).
    /// </summary>
    /// <typeparam name="T">The type to convert the value to.</typeparam>
    /// <param name="keyPath">The colon-separated key path.</param>
    /// <returns>The value at the path converted to type T, or default(T) if the path is not found, the node is null, or conversion fails.</returns>
    public T? GetValue<T>(string keyPath)
    {
        var root = ReadJsonFile();
        var node = GetNode(keyPath, in root);

        // If node is null (path not found or navigation failed), return default(T)
        if (node == null)
        {
            return default;
        }

        // If node is an object or array, it's not a simple value - return default(T)
        if (node is JsonObject || node is JsonArray)
        {
            Log.Error($"Error: Node at path '{keyPath}' is a {node.GetType().Name}, not a simple value. Returning default({typeof(T).Name}).");
            return default;
        }

        // Node is a JsonValue (string, number, boolean, null)
        try
        {
            // Use the built-in GetValue<T> on JsonValue
            return node.GetValue<T>();
        }
        catch (JsonException ex)
        {
            // Conversion failed
            Log.Error($"Error converting value at path '{keyPath}' to type {typeof(T).Name}: {ex.Message}. Returning default({typeof(T).Name}).");
            return default;
        }
        catch (InvalidOperationException ex)
        {
            // Happens if node.GetValue<T>() is called on a non-value node (should be caught by the check above, but safety)
            Log.Error($"Error: Node at path '{keyPath}' is not a value node: {ex.Message}. Returning default({typeof(T).Name}).");
            return default;
        }
    }

    /// <summary>
    /// Gets the value at the specified key path as a string.
    /// Mimics IConfiguration's string indexer behavior (returns null for missing/null paths/values).
    /// </summary>
    /// <param name="keyPath">The colon-separated key path.</param>
    /// <returns>The value at the path as a string, or null if the path is not found, the node is null, or it's not a simple value.</returns>
    public string? GetValue(string keyPath)
    {
        // Reuse GetValue<string> for consistency with IConfiguration string access
        return GetValue<string>(keyPath);
    }

    /// <summary>
    /// Sets the value for a specific key path in the JSON file.
    /// Handles navigation through objects (:) and arrays (integer index).
    /// The new value is provided as a string and wrapped into a JsonValue.
    /// </summary>
    /// <param name="keyPath">The colon-separated key path (e.g., "Settings:Database:ConnectionString", "Items:0:Name").</param>
    /// <param name="newValueString">The new string value to set for the key.</param>
    /// <returns>True if the value was successfully set, false otherwise.</returns>
    /// <remarks>
    /// This method simplifies setting by always treating the new value as a string.
    /// For setting JSON numbers, booleans, nulls, arrays, or objects, you would need
    /// to pass the new value as a JsonNode or JsonElement, or add overloads.
    /// This implementation assumes intermediate nodes in the path already exist.
    /// </remarks>
    public bool SetValue(string keyPath, string newValueString)
    {
        if (string.IsNullOrWhiteSpace(keyPath))
        {
            Log.Error("Key path cannot be null or whitespace.");
            return false;
        }

        var root = ReadJsonFile();
        if (root == null)
        {
            return false; // Reading failed or file not found
        }

        string[] pathSegments = keyPath.Split(':');
        if (pathSegments.Length == 0) // Should not happen with Split(':') on non-empty string
        {
            Log.Error("Invalid key path.");
            return false;
        }
        string lastSegment = pathSegments.Last();
        string parentPath = string.Join(":", pathSegments.Take(pathSegments.Length - 1)); // Path to the parent node

        // Get the parent node. If parentPath is empty, the parent is the root node itself.
        JsonNode? parentNode = string.IsNullOrEmpty(parentPath) ? root : GetNode(parentPath, in root);

        if (parentNode == null)
        {
            Log.Error($"Error: Parent node not found or is null at path '{parentPath}'. Cannot set value for '{lastSegment}'.");
            return false;
        }

        // Set the value on the parent node using the last segment (key or index)
        if (parentNode is JsonObject objParent)
        {
            // Parent is an object, last segment is a property name
            objParent[lastSegment] = newValueString; // Set the value (wraps string in JsonValue)
            return WriteJsonFile(root); // Write the modified root back
        }
        else if (parentNode is JsonArray arrParent)
        {
            // Parent is an array, last segment must be an integer index
            if (int.TryParse(lastSegment, out int index) && index >= 0 && index < arrParent.Count)
            {
                arrParent[index] = newValueString; // Set the value at the array index
                return WriteJsonFile(root); // Write the modified root back
            }
            else
            {
                Log.Error($"Error: Invalid array index segment '{lastSegment}' at path '{keyPath}'. Parent node is an array, but the last segment is not a valid index.");
                return false; // Invalid array index
            }
        }
        else
        {
            // Parent is a value node (JsonValue) or some other unexpected type, cannot set a property/index on it
            Log.Error($"Error: Cannot set value. Parent node at path '{parentPath}' is a {parentNode.GetType().Name}, not an object or array.");
            return false;
        }
    }

    // --- You could add more SetValue overloads here to handle different types ---
    // public bool SetValue<T>(string keyPath, T newValue) { ... } // Serializes T to JsonNode
    // public bool SetValue(string keyPath, JsonNode? newNode) { ... } // Sets a JsonNode directly
}