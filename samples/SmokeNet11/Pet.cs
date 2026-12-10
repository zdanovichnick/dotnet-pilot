namespace SmokeNet11;

public sealed record Cat(string Name);
public sealed record Dog(string Name);
public union Pet(Cat, Dog);

public static class PetNames
{
    public static string GetName(Pet pet) => pet switch
    {
        Cat cat => cat.Name,
        Dog dog => dog.Name,
    };
}
