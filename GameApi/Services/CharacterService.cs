using GameApi.Data;
using GameApi.DTOs;
using GameApi.Models;
using Microsoft.EntityFrameworkCore;

namespace GameApi.Services;

public class CharacterService
{
    private readonly AppDbContext db;

    public CharacterService(AppDbContext db)
    {
        this.db = db;
    }

    public static void ApplyStats(Character character)
    {
        CharacterClass? item = character.Class;
        if (item is null) return;
        character.Hp = item.BaseHp + (character.Level - 1) * item.HpPerLevel;
        character.Attack = item.BaseAttack + (character.Level - 1) * item.AttackPerLevel;
        character.Defense = item.BaseDefense + (character.Level - 1) * item.DefensePerLevel;
    }

    public static CharacterResponse ToResponse(Character character)
    {
        return new CharacterResponse(
            character.Id,
            character.Name,
            character.ClassId,
            character.Class?.Name ?? string.Empty,
            character.Level,
            character.Hp,
            character.Attack,
            character.Defense,
            character.AccountId);
    }

    private IQueryable<Character> WithClass() => db.Characters.Include(character => character.Class);

    public async Task<List<CharacterResponse>> GetMineAsync(int accountId)
    {
        return await WithClass()
            .Where(character => character.AccountId == accountId)
            .OrderBy(character => character.Id)
            .Select(character => new CharacterResponse(
                character.Id, character.Name, character.ClassId, character.Class!.Name,
                character.Level, character.Hp, character.Attack, character.Defense, character.AccountId))
            .ToListAsync();
    }

    public async Task<CharacterResponse?> CreateAsync(int accountId, CreateCharacterRequest request)
    {
        CharacterClass? item = await db.CharacterClasses.FindAsync(request.ClassId);
        if (item is null)
        {
            return null;
        }

        Character character = new Character
        {
            Name = request.Name.Trim(),
            ClassId = request.ClassId,
            Class = item,
            Level = 1,
            AccountId = accountId,
            CreatedAt = DateTime.UtcNow
        };
        ApplyStats(character);

        db.Characters.Add(character);
        await db.SaveChangesAsync();
        return ToResponse(character);
    }

    public async Task<CharacterResponse?> UpdateAsync(int accountId, int characterId, UpdateCharacterRequest request)
    {
        Character? character = await WithClass()
            .FirstOrDefaultAsync(item => item.Id == characterId && item.AccountId == accountId);
        if (character is null)
        {
            return null;
        }

        character.Name = request.Name.Trim();
        await db.SaveChangesAsync();
        return ToResponse(character);
    }

    public async Task<bool> DeleteAsync(int accountId, int characterId)
    {
        Character? character = await db.Characters.FindAsync(characterId);
        if (character is null || character.AccountId != accountId)
        {
            return false;
        }

        db.Characters.Remove(character);
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<CharacterResponse?> LevelUpAsync(int accountId, int characterId)
    {
        Character? character = await WithClass()
            .FirstOrDefaultAsync(item => item.Id == characterId && item.AccountId == accountId);
        if (character is null)
        {
            return null;
        }
        if (character.Level >= 100)
        {
            throw new InvalidOperationException("MAX_LEVEL");
        }

        character.Level += 1;
        ApplyStats(character);
        await db.SaveChangesAsync();
        return ToResponse(character);
    }
}
