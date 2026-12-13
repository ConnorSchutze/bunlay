using System.Text.Json;

namespace Bunlay.Core.Characters;

/// <summary>Reads and validates 1 character folder.</summary>
public static class ManifestLoader
{
    /// <summary>The manifest format this build reads.</summary>
    public const int SupportedFormatVersion = 1;

    /// <summary>The animation every character must have.</summary>
    public const string RequiredAnimation = "idle";

    /// <summary>The shortest duration when a manifest entry omits it.</summary>
    public const double DefaultMinSeconds = 1.5;

    /// <summary>The longest duration when a manifest entry omits it.</summary>
    public const double DefaultMaxSeconds = 4;

    private static readonly string[] AllowedDirections = ["front", "back", "left", "right"];

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    /// <summary>Loads and validates the character in the given folder.</summary>
    /// <returns>The validated manifest, with absolute sheet paths.</returns>
    /// <exception cref="ManifestException">The character is not valid.</exception>
    public static CharacterManifest Load(string characterDirectory)
    {
        string manifestPath = Path.Combine(characterDirectory, "manifest.json");
        if (!File.Exists(manifestPath))
        {
            throw new ManifestException(characterDirectory, ["manifest.json is absent."]);
        }

        ManifestDto? dto;
        try
        {
            dto = JsonSerializer.Deserialize<ManifestDto>(
                File.ReadAllText(manifestPath), JsonOptions);
        }
        catch (JsonException exception)
        {
            throw new ManifestException(
                characterDirectory, [$"manifest.json is not valid JSON: {exception.Message}"]);
        }
        if (dto is null)
        {
            throw new ManifestException(characterDirectory, ["manifest.json is empty."]);
        }

        // The format gate comes first. For an unknown format, field
        // validation would report nonsense errors.
        if (dto.FormatVersion != SupportedFormatVersion)
        {
            throw new ManifestException(characterDirectory,
                [$"formatVersion is {dto.FormatVersion}; this build reads format {SupportedFormatVersion}."]);
        }

        List<string> errors = [];

        if (string.IsNullOrWhiteSpace(dto.Name))
        {
            errors.Add("name is absent or empty.");
        }

        int frameWidth = 0;
        int frameHeight = 0;
        if (dto.FrameSize is not { Length: 2 } size || size[0] < 1 || size[1] < 1)
        {
            errors.Add("frameSize must be 2 positive numbers: [width, height].");
        }
        else
        {
            frameWidth = size[0];
            frameHeight = size[1];
        }

        int displaySize = dto.DisplaySize ?? frameWidth;
        if (dto.DisplaySize is < 1)
        {
            errors.Add("displaySize must be 1 or greater.");
        }

        Dictionary<string, AnimationSpec> animations = [];
        if (dto.Animations is null || dto.Animations.Count == 0)
        {
            errors.Add("animations is absent or empty.");
        }
        else
        {
            if (!dto.Animations.ContainsKey(RequiredAnimation))
            {
                errors.Add($"The required animation \"{RequiredAnimation}\" is absent.");
            }
            foreach ((string name, AnimationDto animation) in dto.Animations)
            {
                AnimationSpec? spec = ValidateAnimation(
                    characterDirectory, name, animation, frameWidth, frameHeight, errors);
                if (spec is not null)
                {
                    animations[name] = spec;
                }
            }
        }

        Dictionary<string, BehaviorSpec> behaviors = [];
        double idleMinSeconds = DefaultMinSeconds;
        double idleMaxSeconds = DefaultMaxSeconds;
        foreach ((string name, BehaviorDto behavior) in dto.Behaviors ?? [])
        {
            // The idle entry sets only the rest time between behaviors.
            if (name == RequiredAnimation)
            {
                if (behavior.Weight != 0 || behavior.Speed != 0 || behavior.Then is not null)
                {
                    errors.Add($"Behavior \"{name}\": only minSeconds and "
                        + "maxSeconds apply to idle.");
                }
                idleMinSeconds = behavior.MinSeconds ?? DefaultMinSeconds;
                idleMaxSeconds = behavior.MaxSeconds ?? DefaultMaxSeconds;
                if (double.IsNaN(idleMinSeconds) || idleMinSeconds <= 0)
                {
                    errors.Add($"Behavior \"{name}\": minSeconds must be greater than 0.");
                }
                else if (double.IsNaN(idleMaxSeconds) || idleMaxSeconds < idleMinSeconds)
                {
                    errors.Add($"Behavior \"{name}\": maxSeconds must not be "
                        + "less than minSeconds.");
                }
                continue;
            }
            int errorCountBefore = errors.Count;
            AnimationDto? animation = null;
            if (dto.Animations is null || !dto.Animations.TryGetValue(name, out animation))
            {
                errors.Add($"Behavior \"{name}\": no animation has this name.");
            }
            if (double.IsNaN(behavior.Weight) || behavior.Weight < 0)
            {
                errors.Add($"Behavior \"{name}\": weight must be 0 or greater.");
            }
            if (double.IsNaN(behavior.Speed) || behavior.Speed < 0)
            {
                errors.Add($"Behavior \"{name}\": speed must be 0 or greater.");
            }
            double minSeconds = behavior.MinSeconds ?? DefaultMinSeconds;
            double maxSeconds = behavior.MaxSeconds ?? DefaultMaxSeconds;
            if (double.IsNaN(minSeconds) || minSeconds <= 0)
            {
                errors.Add($"Behavior \"{name}\": minSeconds must be greater than 0.");
            }
            else if (double.IsNaN(maxSeconds) || maxSeconds < minSeconds)
            {
                errors.Add($"Behavior \"{name}\": maxSeconds must not be less than minSeconds.");
            }
            if (behavior.Speed > 0 && animation is not null)
            {
                string[] directions = animation.Directions ?? ["front"];
                if (!directions.Contains("left") && !directions.Contains("right"))
                {
                    errors.Add($"Behavior \"{name}\": a moving behavior needs a "
                        + "\"left\" or \"right\" direction in its animation.");
                }
            }
            if (behavior.Then is not null)
            {
                if (dto.Animations is null || !dto.Animations.ContainsKey(behavior.Then))
                {
                    errors.Add($"Behavior \"{name}\": then names the unknown "
                        + $"animation \"{behavior.Then}\".");
                }
                if (animation is not null && (animation.Loop ?? true))
                {
                    errors.Add($"Behavior \"{name}\": then requires a non-looping "
                        + "animation, so the switch has a defined moment.");
                }
            }
            if (errors.Count == errorCountBefore)
            {
                behaviors[name] = new BehaviorSpec(
                    behavior.Weight, behavior.Speed, minSeconds, maxSeconds, behavior.Then);
            }
        }

        Dictionary<string, FidgetSpec> fidgets = [];
        foreach ((string name, FidgetDto fidget) in dto.Fidgets ?? [])
        {
            int errorCountBefore = errors.Count;
            if (dto.Animations is null
                || !dto.Animations.TryGetValue(name, out AnimationDto? animation))
            {
                errors.Add($"Fidget \"{name}\": no animation has this name.");
            }
            else if (animation.Loop ?? true)
            {
                errors.Add($"Fidget \"{name}\": the animation must not loop, "
                    + "so the fidget has an end.");
            }
            if (dto.Behaviors is not null && dto.Behaviors.ContainsKey(name))
            {
                errors.Add($"Fidget \"{name}\": the name is also a behavior. Use 1 role.");
            }
            if (double.IsNaN(fidget.MinSeconds) || fidget.MinSeconds <= 0)
            {
                errors.Add($"Fidget \"{name}\": minSeconds must be greater than 0.");
            }
            else if (double.IsNaN(fidget.MaxSeconds) || fidget.MaxSeconds < fidget.MinSeconds)
            {
                errors.Add($"Fidget \"{name}\": maxSeconds must not be less than minSeconds.");
            }
            if (fidget.Behaviors is not { Length: > 0 })
            {
                errors.Add($"Fidget \"{name}\": behaviors must name at least 1 behavior.");
            }
            else
            {
                foreach (string state in fidget.Behaviors)
                {
                    if (state != RequiredAnimation
                        && (dto.Behaviors is null || !dto.Behaviors.ContainsKey(state)))
                    {
                        errors.Add($"Fidget \"{name}\": behaviors names the "
                            + $"unknown behavior \"{state}\".");
                    }
                }
            }
            if (errors.Count == errorCountBefore)
            {
                fidgets[name] = new FidgetSpec(
                    fidget.MinSeconds, fidget.MaxSeconds, fidget.Behaviors!);
            }
        }

        if (errors.Count > 0)
        {
            throw new ManifestException(characterDirectory, errors);
        }

        return new CharacterManifest(
            dto.FormatVersion, dto.Name!, frameWidth, frameHeight,
            displaySize, animations, behaviors, fidgets,
            new IdleSpec(idleMinSeconds, idleMaxSeconds));
    }

    private static AnimationSpec? ValidateAnimation(
        string characterDirectory,
        string name,
        AnimationDto dto,
        int frameWidth,
        int frameHeight,
        List<string> errors)
    {
        int errorCountBefore = errors.Count;

        if (string.IsNullOrWhiteSpace(dto.Sheet))
        {
            errors.Add($"Animation \"{name}\": sheet is absent or empty.");
        }
        if (dto.Frames < 1)
        {
            errors.Add($"Animation \"{name}\": frames must be 1 or greater.");
        }
        if (double.IsNaN(dto.Fps) || dto.Fps <= 0)
        {
            errors.Add($"Animation \"{name}\": fps must be greater than 0.");
        }

        string[] directions = dto.Directions ?? ["front"];
        if (directions.Length == 0)
        {
            errors.Add($"Animation \"{name}\": directions is empty.");
        }
        foreach (string direction in directions)
        {
            if (!AllowedDirections.Contains(direction))
            {
                errors.Add(
                    $"Animation \"{name}\": direction \"{direction}\" is unknown. "
                    + $"Allowed: {string.Join(", ", AllowedDirections)}.");
            }
        }
        if (directions.Distinct().Count() != directions.Length)
        {
            errors.Add($"Animation \"{name}\": directions contains a duplicate.");
        }

        string? sheetPath = null;
        if (!string.IsNullOrWhiteSpace(dto.Sheet))
        {
            string root = Path.GetFullPath(characterDirectory);
            string candidate = Path.GetFullPath(Path.Combine(root, dto.Sheet));
            if (!candidate.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            {
                errors.Add($"Animation \"{name}\": sheet points outside the character folder.");
            }
            else if (!File.Exists(candidate))
            {
                errors.Add($"Animation \"{name}\": sheet file '{dto.Sheet}' is absent.");
            }
            else
            {
                sheetPath = candidate;
            }
        }

        if (sheetPath is not null && errors.Count == errorCountBefore && frameWidth > 0)
        {
            try
            {
                (int width, int height) = PngInfo.ReadSize(sheetPath);
                int expectedWidth = frameWidth * dto.Frames;
                int expectedHeight = frameHeight * directions.Length;
                if (width != expectedWidth || height != expectedHeight)
                {
                    errors.Add(
                        $"Animation \"{name}\": sheet is {width}x{height}, "
                        + $"but frames={dto.Frames} and {directions.Length} direction(s) "
                        + $"at {frameWidth}x{frameHeight} require {expectedWidth}x{expectedHeight}.");
                }
            }
            catch (InvalidDataException exception)
            {
                errors.Add($"Animation \"{name}\": {exception.Message}");
            }
        }

        if (errors.Count > errorCountBefore)
        {
            return null;
        }

        // A single drawn side gives the opposite side through a flip.
        bool left = directions.Contains("left");
        bool right = directions.Contains("right");
        string? mirrored = left == right ? null : (left ? "right" : "left");

        return new AnimationSpec(
            sheetPath!, dto.Frames, dto.Fps, dto.Loop ?? true, directions, mirrored);
    }

    private sealed record ManifestDto(
        int FormatVersion,
        string? Name,
        int[]? FrameSize,
        Dictionary<string, AnimationDto>? Animations,
        Dictionary<string, BehaviorDto>? Behaviors,
        int? DisplaySize = null,
        Dictionary<string, FidgetDto>? Fidgets = null);

    private sealed record AnimationDto(
        string? Sheet,
        int Frames,
        double Fps,
        bool? Loop,
        string[]? Directions);

    private sealed record BehaviorDto(
        double Weight,
        double Speed = 0,
        double? MinSeconds = null,
        double? MaxSeconds = null,
        string? Then = null);

    private sealed record FidgetDto(
        double MinSeconds,
        double MaxSeconds,
        string[]? Behaviors = null);
}
