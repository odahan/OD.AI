namespace OD.AI;

/// <summary>Holds a selected option and its provider-reported distribution.</summary>
/// <param name="Model">The model identifier returned by the provider.</param>
/// <param name="Option">The exact selected option key.</param>
/// <param name="Probabilities">The probabilities keyed by the requested options.</param>
/// <param name="Confidence">The provider-reported confidence on a zero-to-one scale.</param>
public sealed record ChoiceDecision(string Model, string Option, IReadOnlyDictionary<string, double> Probabilities, double Confidence);

/// <summary>Holds the probability of an affirmative answer. The caller selects any decision threshold.</summary>
/// <param name="Model">The model identifier returned by the provider.</param>
/// <param name="ProbabilityOfTrue">The probability of an affirmative answer on a zero-to-one scale.</param>
public sealed record BinaryDecision(string Model, double ProbabilityOfTrue);

/// <summary>Holds a possibly fractional score on the requested zero-based scale.</summary>
/// <param name="Model">The model identifier returned by the provider.</param>
/// <param name="Score">The expected score in zero-based rubric levels.</param>
/// <param name="Probabilities">The probabilities in rubric order.</param>
/// <param name="Confidence">The provider-reported confidence on a zero-to-one scale.</param>
public sealed record ScoreDecision(string Model, double Score, IReadOnlyList<double> Probabilities, double Confidence);
