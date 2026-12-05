namespace Dr.NutrizioNino.Models.Dto;

/// <summary>Sezione dei pasti. <see cref="StartTime"/> = orario di inizio usato per dedurre la sezione dall'ora (null = mai dedotta).</summary>
public record SimulationSectionDto(Guid Id, string Name, int DisplayOrder, bool IsActive, TimeOnly? StartTime = null);

/// <summary>Nuova sezione: nome e orario di inizio facoltativo.</summary>
public record CreateSimulationSectionDto(string Name, TimeOnly? StartTime = null);

/// <summary>Modifica di una sezione: nome e orario di inizio (null = nessun orario).</summary>
public record UpdateSimulationSectionDto(string Name, TimeOnly? StartTime = null);

public record SimulationSectionReorderItem(Guid Id, int DisplayOrder);
