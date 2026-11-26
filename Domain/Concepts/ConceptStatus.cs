namespace TeachBack.Domain.Concepts;

/// <summary>Progress during a session.</summary>
public enum ConceptStatus { NotExplored, InProgress, Clarifying, Understood }

/// <summary>Assessment used for evaluations and the final report.</summary>
public enum FinalConceptStatus { Understood, Partial, Incorrect, NotAddressed }