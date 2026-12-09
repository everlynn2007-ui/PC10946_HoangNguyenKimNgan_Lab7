using GameApi.Data;
using GameApi.DTOs;
using Microsoft.EntityFrameworkCore;

namespace GameApi.Services;

public class ClassService
{
    private readonly AppDbContext db;

    public ClassService(AppDbContext db)
    {
        this.db = db;
    }

    public async Task<List<ClassResponse>> GetAllAsync()
    {
        return await db.CharacterClasses
            .OrderBy(item => item.Id)
            .Select(item => new ClassResponse(
                item.Id, item.Name, item.BaseHp, item.BaseAttack, item.BaseDefense,
                item.HpPerLevel, item.AttackPerLevel, item.DefensePerLevel))
            .ToListAsync();
    }
}
