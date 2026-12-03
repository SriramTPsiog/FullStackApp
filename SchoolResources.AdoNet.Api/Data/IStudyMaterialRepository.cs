using System.Data;
using SchoolResources.AdoNet.Api.Models;
    namespace SchoolResources.AdoNet.Api.Data
{
    public interface IStudyMaterialRepository
    {
        Task<IReadOnlyList<StudyMaterial>> GetAllAsync(CancellationToken cancellationToken);
        Task<StudyMaterial> CreateAsync(StudyMaterialInput Input, CancellationToken cancellationToken);
        Task<bool> UpdateAsync(int id, StudyMaterialInput input, CancellationToken cancellationToken);
        Task<bool> DeleteAsync(int id, CancellationToken cancellationToken);
    }
}
