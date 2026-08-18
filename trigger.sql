CREATE TRIGGER trg_CoverageAudits
ON Coverages
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    -- Check if Tier or EmployeeContribution changed
    IF UPDATE(Tier) OR UPDATE(EmployeeContribution)
    BEGIN
        INSERT INTO CoverageAuditLogs(CoverageId, OldTier, NewTier, ChangedDate)
        SELECT 
            i.Id AS CoverageId,
            d.Tier AS OldTier,
            i.Tier AS NewTier,
            GETUTCDATE() AS ChangedDate
        FROM inserted i
        INNER JOIN deleted d ON i.Id = d.Id
        WHERE i.Tier != d.Tier OR i.EmployeeContribution != d.EmployeeContribution;
    END
END;