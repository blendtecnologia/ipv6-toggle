// SPDX-License-Identifier: GPL-2.0-or-later
// © 2026 Samuel Edson / Blend Tecnologia
using System.Text.Json;

namespace IPv6Toggle.Core;

/// <summary>Arquivos em %LOCALAPPDATA%\IPv6Toggle: config.json (opcional) e original-state.json.</summary>
public sealed class StateStore
{
    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };

    public string Directory { get; }
    public string ConfigPath => Path.Combine(Directory, "config.json");
    public string SnapshotPath => Path.Combine(Directory, "original-state.json");

    public StateStore(string directory) => Directory = directory;

    public static string DefaultDirectory() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "IPv6Toggle");

    public AppConfig LoadConfig()
    {
        try
        {
            return File.Exists(ConfigPath) ? AppConfig.Parse(File.ReadAllText(ConfigPath)) : AppConfig.Default;
        }
        catch (IOException ex) { return new AppConfig { Error = "Não foi possível ler config.json: " + ex.Message }; }
        catch (UnauthorizedAccessException ex) { return new AppConfig { Error = "Sem acesso a config.json: " + ex.Message }; }
    }

    public OriginalSnapshot? LoadSnapshot()
    {
        try
        {
            if (!File.Exists(SnapshotPath)) return null;
            var dto = JsonSerializer.Deserialize<SnapshotDto>(File.ReadAllText(SnapshotPath));
            if (dto?.Entries is null) return null;
            return new OriginalSnapshot(
                dto.CapturedAtUtc,
                dto.Entries.Where(e => e is not null && !string.IsNullOrWhiteSpace(e.Name))
                           .Select(e => new SnapshotEntry(e.Guid ?? "", e.Name!, e.Ipv6Enabled))
                           .ToList());
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            return null; // snapshot corrompido: tratado como inexistente
        }
    }

    public bool HasSnapshot() => LoadSnapshot() is not null;

    /// <summary>Grava de forma atômica (arquivo temporário + troca).</summary>
    public void SaveSnapshot(OriginalSnapshot snapshot)
    {
        System.IO.Directory.CreateDirectory(Directory);
        var dto = new SnapshotDto
        {
            CapturedAtUtc = snapshot.CapturedAtUtc,
            Entries = snapshot.Entries.Select(e => new EntryDto { Guid = e.Guid, Name = e.Name, Ipv6Enabled = e.Ipv6Enabled }).ToList(),
        };
        var tmp = SnapshotPath + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(dto, JsonOpts));
        File.Move(tmp, SnapshotPath, overwrite: true);
    }

    public void DeleteSnapshot()
    {
        try { File.Delete(SnapshotPath); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

    private sealed class SnapshotDto
    {
        public DateTime CapturedAtUtc { get; set; }
        public List<EntryDto>? Entries { get; set; }
    }

    private sealed class EntryDto
    {
        public string? Guid { get; set; }
        public string? Name { get; set; }
        public bool Ipv6Enabled { get; set; }
    }
}
