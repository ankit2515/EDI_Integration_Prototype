CREATE PROCEDURE sp_GetEnrollmentSummary
    @EmployeeId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT 
        e.Id AS EmployeeId,
        e.FirstName + ' ' + e.LastName AS EmployeeName,
        e.EmployeeNumber,
        e.Status AS EmployeeStatus,
        e.TerminationDate,
        c.Id AS CoverageId,
        p.PlanType,
        p.PlanCode,
        c.Tier,
        c.EmployeeContribution,
        c.EmployerContribution,
        c.EffectiveDate,
        c.TermDate,
        c.EnrollmentStatus,
        c.CobraEndDate,
        d.FirstName + ' ' + d.LastName AS DependentName,
        d.Relationship AS DependentRelationship
    FROM Employees e
    LEFT JOIN Coverages c ON e.Id = c.EmployeeId
    LEFT JOIN Plans p ON c.PlanId = p.Id
    LEFT JOIN Dependents d ON c.DependentId = d.Id
    WHERE e.Id = @EmployeeId
    ORDER BY c.EffectiveDate DESC;
END;