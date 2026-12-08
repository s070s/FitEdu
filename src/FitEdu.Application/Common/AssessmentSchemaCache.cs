using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Caching.Memory;

namespace FitEdu.Application.Common;

/// <summary>
/// The in-process cache of an assessment's schema resolved to one language. The student service fills it;
/// every admin change to a definition (edit, publish, unpublish, delete) evicts it, so a student never sees
/// questions the submit check no longer accepts. The key carries a fingerprint of the schema JSON, so an
/// entry written from an old schema after an eviction (a read that raced the save) is never served for the
/// changed schema: its key no longer matches.
/// </summary>
public static class AssessmentSchemaCache
{
    /// <summary>How long a resolved schema stays cached when no admin change evicts it earlier.</summary>
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(30);

    // An eviction only knows the assessment id, not the fingerprints cached under it, so every key written
    // for an id is tracked here and removed together.
    private static readonly ConcurrentDictionary<Guid, ConcurrentDictionary<string, byte>> KeysById = new();

    public static string Key(Guid assessmentId, bool isEl, string schemaJson)
    {
        var fingerprint = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(schemaJson)), 0, 8);
        return $"schema:{assessmentId}:{(isEl ? "el" : "en")}:{fingerprint}";
    }

    /// <summary>The cached resolved schema for this exact schema JSON, or the result of <paramref name="resolve"/>, cached.</summary>
    public static string GetOrResolve(IMemoryCache cache, Guid assessmentId, string schemaJson, bool isEl, Func<string> resolve)
    {
        var key = Key(assessmentId, isEl, schemaJson);
        KeysById.GetOrAdd(assessmentId, _ => new ConcurrentDictionary<string, byte>())[key] = 0;

        return cache.GetOrCreate(key, entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = Lifetime;
            return resolve();
        })!;
    }

    public static void Evict(IMemoryCache cache, Guid assessmentId)
    {
        if (!KeysById.TryRemove(assessmentId, out var keys))
            return;

        foreach (var key in keys.Keys)
            cache.Remove(key);
    }
}
