using feedbacker.Application;
using feedbacker.Domain;

namespace feedbacker.Infrastructure;

public class XlsxDataReader(Stream stream) : IDataReader
{
    public Task<StudentResponse> ReadAsync(CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }
}