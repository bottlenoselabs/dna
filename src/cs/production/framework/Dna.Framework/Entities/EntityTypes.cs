// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class EntityTypes
{
    public const int MaximumRegistrationCount = 8;

    private static EntityRegistrations _registrations;
    private static int _registrationCount;

    public static void Register<T>()
        where T : unmanaged, IEntityTypeRegistration
    {
        if (EntityRegistrationFunctions<T>.IsRegistered)
        {
            default(T).Register(default);
            return;
        }

        if (_registrationCount >= MaximumRegistrationCount)
        {
            Checks.Fail("There can be at most {0} registrations of entity types, one for each assembly, and one more was made."u8, MaximumRegistrationCount);
            return;
        }

        var registration = default(EntityRegistrationFunction);
        unsafe
        {
            registration.Register = &EntityRegistrationFunctions<T>.Register;
        }

        _registrations[_registrationCount] = registration;
        _registrationCount++;
        EntityRegistrationFunctions<T>.IsRegistered = true;
        default(T).Register(default);
    }

    internal static void WriteDescribers(Span<EntityTypeFunctions> describers)
    {
        describers.Clear();
        RegisterAll(new EntityTypeRegistry(describers));
    }

    internal static void RegisterAll(EntityTypeRegistry registry)
    {
        for (var i = 0; i < _registrationCount; i++)
        {
            unsafe
            {
                _registrations[i].Register(registry);
            }
        }
    }
}
