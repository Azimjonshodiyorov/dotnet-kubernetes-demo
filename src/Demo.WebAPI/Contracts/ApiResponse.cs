namespace Demo.WebAPI.Contracts;
// HTTP transport modeli; Domain va Application bundan mustaqil.
public sealed record ApiResponse<T>(bool Success,T Data,string TraceId);
