using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Database.Persistence;

namespace PolyBucket.Api.Features.ModelModeration.Repository;

public class ModelQueueNotificationRecipientRepository(PolyBucketDbContext context) : IModelQueueNotificationRecipientRepository
{
    private readonly PolyBucketDbContext _context = context;
    private const int AdminPriority = 1000;

    public async Task<IReadOnlyList<Guid>> GetUserIdsWithQueuePermissionAsync(Guid excludeUserId, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var permission = PermissionConstants.MODERATION_VIEW_QUEUE;

        return await _context.Database.SqlQuery<Guid>($"""
            WITH RECURSIVE role_chain AS (
                SELECT r."Id" AS "RoleId", r."ParentRoleId", r."Id" AS "OriginRoleId", 0 AS "Depth"
                FROM "Roles" r
                UNION ALL
                SELECT parent."Id", parent."ParentRoleId", chain."OriginRoleId", chain."Depth" + 1
                FROM "Roles" parent
                INNER JOIN role_chain chain ON parent."Id" = chain."ParentRoleId"
                WHERE chain."Depth" < 16
            ),
            granted_roles AS (
                SELECT DISTINCT chain."OriginRoleId" AS "RoleId"
                FROM role_chain chain
                INNER JOIN "RolePermissions" rp ON rp."RoleId" = chain."RoleId" AND rp."IsGranted" = TRUE
                INNER JOIN "Permissions" p ON p."Id" = rp."PermissionId" AND p."Name" = {permission}
            )
            SELECT u."Id" AS "Value"
            FROM "Users" u
            LEFT JOIN "Roles" role ON role."Id" = u."RoleId"
            LEFT JOIN "UserPermissions" up
                ON up."UserId" = u."Id"
                AND (up."ExpiresAt" IS NULL OR up."ExpiresAt" > {now})
                AND up."PermissionId" = (
                    SELECT perm."Id" FROM "Permissions" perm WHERE perm."Name" = {permission} LIMIT 1
                )
            WHERE u."DeletedAt" IS NULL
              AND u."IsBanned" = FALSE
              AND u."Id" <> {excludeUserId}
              AND (
                    role."Name" ILIKE 'Admin'
                    OR role."Priority" >= {AdminPriority}
                    OR EXISTS (
                        SELECT 1
                        FROM "UserRoles" membership
                        INNER JOIN "Roles" membershipRole ON membershipRole."Id" = membership."RoleId"
                        WHERE membership."UserId" = u."Id"
                          AND (
                                membershipRole."Name" ILIKE 'Admin'
                                OR membershipRole."Priority" >= {AdminPriority}
                          )
                    )
                    OR (up."UserId" IS NOT NULL AND up."IsGranted" = TRUE)
                    OR (
                        up."UserId" IS NULL
                        AND (
                            u."RoleId" IN (SELECT granted."RoleId" FROM granted_roles granted)
                            OR EXISTS (
                                SELECT 1
                                FROM "UserRoles" membership
                                WHERE membership."UserId" = u."Id"
                                  AND membership."RoleId" IN (SELECT granted."RoleId" FROM granted_roles granted)
                            )
                        )
                    )
              )
            """)
            .ToListAsync(cancellationToken);
    }
}
