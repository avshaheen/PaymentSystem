-- MySQL 8 version of dbo.usp_GetDailyPaymentReport:
-- daily payment count and total amount per provider and status (split by currency).
-- CreationTime is stored in UTC.

-- MySQL has no INCLUDE, so the extra columns go into the index key to keep it covering.
CREATE INDEX IX_Payments_CreationTime_Report
    ON Payments (CreationTime, ProviderId, Status, Currency, Amount);

DROP PROCEDURE IF EXISTS usp_GetDailyPaymentReport;

DELIMITER $$

CREATE PROCEDURE usp_GetDailyPaymentReport(
    IN p_From DATE,
    IN p_To   DATE
)
BEGIN
    SELECT
        DATE(p.CreationTime)    AS `Date`,
        p.ProviderId            AS ProviderId,
        pp.Name                 AS ProviderName,
        p.Status                AS Status,
        p.Currency              AS Currency,
        COUNT(*)                AS PaymentCount,
        SUM(p.Amount)           AS TotalAmount
    FROM Payments AS p
    INNER JOIN PaymentProviders AS pp ON pp.Id = p.ProviderId
    WHERE p.CreationTime >= p_From
      AND p.CreationTime <  DATE_ADD(p_To, INTERVAL 1 DAY)
    GROUP BY DATE(p.CreationTime), p.ProviderId, pp.Name, p.Status, p.Currency
    ORDER BY `Date`, ProviderName, Status, Currency;
END$$

DELIMITER ;

-- CALL usp_GetDailyPaymentReport('2026-11-01', '2026-11-30');
