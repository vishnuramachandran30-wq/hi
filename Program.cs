 SELECT x.emp_code,
             x.emp_name,
             x.branch_id,
             x.branch_name,
             x.designation,
             x.alert_reason,
             x.alert_generation_date,
             x.checklist,
             x.checklist_remark,
             x.checklist_status,
             x.assign_dt,
             x.assign_by,
             x.confirm_by,
             x.confirm_dt,
             x.status
        FROM (
              /* Assigned / Reassigned / Verified */
              
              SELECT TO_CHAR(h.emp_code) AS emp_code,
                      y.emp_name,
                      b.branch_id,
                      b.branch_name,
                      d.designation,
                      a.alert_reason,
                      NULL AS alert_generation_date,
                      c.checklist,
                      m.checklist_remark,
                      CASE
                        WHEN m.checklist_status = 1 THEN
                         'Verified'
                        ELSE
                         'Not Verified'
                      END AS checklist_status,
                      TO_CHAR(h.assign_dt, 'DD-MON-YYYY') AS assign_dt,
                      TO_CHAR(h.assign_by) AS assign_by,
                      TO_CHAR(h.confirm_by) AS confirm_by,
                      TO_CHAR(h.confirm_dt, 'DD-MON-YYYY') AS confirm_dt,
                      CASE
                        WHEN h.status_id = 0 THEN
                         'Assigned'
                        WHEN h.status_id = 1 THEN
                         'Reassigned'
                        WHEN h.status_id = 2 THEN
                         'Verified'
                      END AS status
              
                FROM TBL_HRALERT_INSERT h
                LEFT JOIN employee_master y
                  ON y.emp_code = h.emp_code
                LEFT JOIN branch_detail_new b
                  ON b.branch_id = y.branch_id
                LEFT JOIN designation_mst d
                  ON d.designation_id = y.designation_id
                LEFT JOIN Tbl_hrm_hr_alert_Category a
                  ON a.id = h.alert_id
                LEFT JOIN TBL_HRM_ALERT_CHECKLIST_INSERT m
                  ON m.emp_code = h.emp_code
                LEFT JOIN TBL_HRM_ALERT_CHECKLIST c
                  ON c.id = m.checklist_id
                 WHERE h.assign_dt BETWEEN TO_DATE('01-DEC-2026', 'DD-MON-YYYY')
                      AND TO_DATE('03-DEC-2026', 'DD-MON-YYYY')
              
              UNION ALL
              
              /* Assign Pending */
              
              SELECT TO_CHAR(A.emp_code) emp_code,
                      y.emp_name,
                      b.branch_id,
                      b.branch_name,
                      d.designation,
                      A.alert_reason,
                      alert_generation_date,
                      NULL AS checklist,
                      NULL AS checklist_remark,
                      'Not Verified' AS checklist_status,
                      NULL AS assign_dt,
                      NULL AS assign_by,
                      NULL AS confirm_by,
                      NULL AS confirm_dt,
                      'Assign Pending' AS status
                FROM (SELECT EMP_CODE,
                              LISTAGG(ALERT_REASON, ', ') WITHIN GROUP(ORDER BY ALERT_REASON) ALERT_REASON
                         FROM (SELECT TO_CHAR(F.EMP_CODE) EMP_CODE,
                                      'Proxy Punching' ALERT_REASON
                                 FROM PYTHON_RO_TBL_PROXY_PUNCHING_CONFIRM F
                                 JOIN MANA0809.EMPLOYEE_MASTER T
                                   ON T.EMP_CODE = F.EMP_CODE
                                WHERE T.STATUS_ID IN (1, 6, 10, 4)
                                  AND T.BRANCH_ID <> 0
                                  AND TRUNC(F.PUNCH_DATE) >=
                                      ADD_MONTHS(TRUNC(SYSDATE), -12)
                                GROUP BY F.EMP_CODE
                               HAVING COUNT(DISTINCT TRUNC(F.PUNCH_DATE)) >= 5
                               
                               UNION ALL
                               
                               SELECT TO_CHAR(F.EMP_CODE), 'Warning Memo'
                                 FROM MANA0809.TBL_WARN_INFO_MST F
                                 JOIN MANA0809.EMPLOYEE_MASTER T
                                   ON T.EMP_CODE = F.EMP_CODE
                                WHERE T.STATUS_ID IN (1, 6, 10, 4)
                                  AND T.BRANCH_ID <> 0
                                  AND F.STATUS_ID = 1
                                  AND TRUNC(F.WARN_DT) >=
                                      ADD_MONTHS(TRUNC(SYSDATE), -24)
                                GROUP BY F.EMP_CODE
                               HAVING COUNT(DISTINCT TRUNC(F.WARN_DT)) >= 5
                               
                               UNION ALL
                               
                               SELECT TO_CHAR(F.EMP_CODE),
                                      'Multiple Disciplinary Actions'
                                 FROM MANA0809.TBL_DISCIPLINARY_EMP F
                                 JOIN MANA0809.EMPLOYEE_MASTER T
                                   ON T.EMP_CODE = F.EMP_CODE
                                WHERE T.STATUS_ID IN (1, 6, 10, 4)
                                  AND T.BRANCH_ID <> 0
                                  AND F.STATUS IN (1, 2)
                                  AND F.FROM_DT >= ADD_MONTHS(SYSDATE, -60)
                                GROUP BY F.EMP_CODE
                               HAVING COUNT(*) >= 3
                               
                               UNION ALL
                               
                               SELECT TO_CHAR(F.EMP_CODE),
                                      'Suspension Revocation'
                                 FROM MANA0809.TBL_SEPARATION_DTL F
                                 JOIN MANA0809.EMPLOYEE_MASTER T
                                   ON T.EMP_CODE = F.EMP_CODE
                                WHERE T.STATUS_ID IN (1, 6, 10, 4)
                                  AND T.BRANCH_ID <> 0
                                  AND F.CATEG = 4
                                  AND TRUNC(F.REMARKS_ON) >=
                                      ADD_MONTHS(TRUNC(SYSDATE), -60)
                               
                               UNION ALL
                               
                               SELECT TO_CHAR(F.EMP_CODE), 'Demotion'
                                 FROM MANA0809.TBL_DISCIPLINARY_EMP F
                                 JOIN MANA0809.EMPLOYEE_MASTER T
                                   ON T.EMP_CODE = F.EMP_CODE
                                 JOIN MANA0809.TBL_HRMS_EMPDEMOTION D
                                   ON D.EMP_CODE = F.EMP_CODE
                                WHERE T.STATUS_ID IN (1, 6, 10, 4)
                                  AND T.BRANCH_ID <> 0
                                  AND F.STATUS IN (1, 2)
                                  AND D.STATUS_ID IN (4, 5)
                                  AND F.FROM_DT >= ADD_MONTHS(SYSDATE, -24)
                               
                               UNION ALL
                               
                               SELECT TO_CHAR(EMP_CODE),
                                      'Continuous Warning Memo'
                                 FROM (SELECT EMP_CODE,
                                              WARN_MONTH,
                                              LAG(WARN_MONTH, 1) OVER(PARTITION BY EMP_CODE ORDER BY WARN_MONTH) PRE1,
                                              LAG(WARN_MONTH, 2) OVER(PARTITION BY EMP_CODE ORDER BY WARN_MONTH) PRE2
                                         FROM (SELECT DISTINCT F.EMP_CODE,
                                                               TRUNC(F.WARN_DT,
                                                                     'MM') WARN_MONTH
                                                 FROM MANA0809.TBL_WARN_INFO_MST F
                                                 JOIN MANA0809.EMPLOYEE_MASTER T
                                                   ON T.EMP_CODE = F.EMP_CODE
                                                WHERE T.STATUS_ID IN (1, 6, 10, 4)
                                                  AND T.BRANCH_ID <> 0
                                                  AND TRUNC(F.WARN_DT) >=
                                                      ADD_MONTHS(TRUNC(SYSDATE),
                                                                 -24)))
                                WHERE PRE1 = ADD_MONTHS(WARN_MONTH, -1)
                                  AND PRE2 = ADD_MONTHS(WARN_MONTH, -2)
                               
                               UNION ALL
                               
                               SELECT TO_CHAR(F.EMP_CODE), 'Rejoined Employee'
                                 FROM MANA0809.TBL_DISCIPLINARY_EMP F
                                 JOIN MANA0809.EMPLOYEE_MASTER T
                                   ON T.EMP_CODE = F.EMP_CODE
                                 JOIN MANA0809.TBL_OTHER_VERTICAL_REJOIN V
                                   ON V.OLD_EMPCODE = F.EMP_CODE
                                WHERE T.STATUS_ID IN (1, 6, 10, 4)
                                  AND T.BRANCH_ID <> 0
                                  AND F.STATUS IN (1, 2)
                                  AND F.FROM_DT >= ADD_MONTHS(SYSDATE, -60))
                        GROUP BY EMP_CODE) A
                LEFT JOIN EMPLOYEE_MASTER Y
                  ON TO_CHAR(Y.EMP_CODE) = A.EMP_CODE
                LEFT JOIN BRANCH_DETAIL_NEW B
                  ON B.BRANCH_ID = Y.BRANCH_ID
                LEFT JOIN DESIGNATION_MST D
                  ON D.DESIGNATION_ID = Y.DESIGNATION_ID
                LEFT JOIN tbl_ma_common_alert z
                      on z.emp_code=y.emp_code
                  ON D.DESIGNATION_ID = Y.DESIGNATION_ID
               WHERE NOT EXISTS
               (SELECT 1
                        FROM TBL_HRALERT_INSERT H
                       WHERE TO_CHAR(H.EMP_CODE) = A.EMP_CODE)
              
              ) x
              and z.module_id=3444633
              and 
             WHERE  BETWEEN TO_DATE('01-DEC-2026', 'DD-MON-YYYY')
                      AND TO_DATE('03-DEC-2026', 'DD-MON-YYYY')
       ORDER BY NVL(TO_DATE(x.assign_dt, 'DD-MON-YYYY'),
                    TO_DATE(x.alert_generation_date, 'DD-MON-YYYY')) DESC;
  
