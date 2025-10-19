namespace smartliving.Models;

// These records define the shape of the data for your /api/rank endpoint.
// By placing them here, they can be shared across your application.

public record Weights(
    double Safety,
    double Walk,
    double Environment,
    double Demographics
);

public record RankedArea(
    string Geoid,
    double Score,
    string[] Reasons
);