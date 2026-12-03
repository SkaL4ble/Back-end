USE SkaL4ble;
GO

SET NOCOUNT ON;
GO

-- =============================================================================
-- ATRIBUTOS INERENTES DO SISTEMA
-- =============================================================================

-- __________________________________TipoUsuario__________________________________
INSERT INTO dbo.TipoUsuario (NomeTipoUsuario)
SELECT v.Nome
FROM (VALUES ('Tech Lead'), ('Colaborador')) v(Nome)
WHERE NOT EXISTS (SELECT 1 FROM dbo.TipoUsuario t WHERE t.NomeTipoUsuario = v.Nome);

-- __________________________________Atuacao______________________________________
INSERT INTO dbo.Atuacao (NomeAtuacao)
SELECT v.Nome
FROM (VALUES
    ('Backend'),
    ('Frontend'),
    ('Fullstack'),
    ('Docker'),
    ('Data Engineering'),
    ('Cybersecurity')
) v(Nome)
WHERE NOT EXISTS (
    SELECT 1
    FROM dbo.Atuacao a
    WHERE a.NomeAtuacao = v.Nome
);

-- __________________________________Cargo________________________________________
INSERT INTO dbo.Cargo (NomeCargo)
SELECT v.Nome
FROM (VALUES ('Estagiario'), ('Desenvolvedor Junior'), ('Desenvolvedor Pleno'), ('Desenvolvedor Senior')) v(Nome)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Cargo c WHERE c.NomeCargo = v.Nome);

-- __________________________________TipoTicket___________________________________
INSERT INTO dbo.TipoTicket (NomeTipoTicket)
SELECT v.Nome
FROM (VALUES
    ('Backend'),
    ('Frontend'),
    ('Docker'),
    ('Banco de Dados')
) v(Nome)
WHERE NOT EXISTS (
    SELECT 1
    FROM dbo.TipoTicket t
    WHERE t.NomeTipoTicket = v.Nome
);
GO

-- __________________________________StatusTicket_________________________________
INSERT INTO dbo.StatusTicket (NomeStatusTicket)
SELECT v.Nome
FROM (VALUES ('Concluido'), ('Em Andamento'), ('Pendente'), ('Transferencia')) v(Nome)
WHERE NOT EXISTS (SELECT 1 FROM dbo.StatusTicket s WHERE s.NomeStatusTicket = v.Nome);

-- __________________________________TipoProjeto__________________________________
INSERT INTO dbo.TipoProjeto (NomeTipoProjeto)
SELECT v.Nome
FROM (VALUES ('Projeto Teste'), ('API'), ('Web')) v(Nome)
WHERE NOT EXISTS (SELECT 1 FROM dbo.TipoProjeto t WHERE t.NomeTipoProjeto = v.Nome);

-- __________________________________StatusProjeto________________________________
INSERT INTO dbo.StatusProjeto (NomeStatusProjeto)
SELECT v.Nome
FROM (VALUES ('Em Andamento'), ('Concluido')) v(Nome)
WHERE NOT EXISTS (SELECT 1 FROM dbo.StatusProjeto s WHERE s.NomeStatusProjeto = v.Nome);

-- __________________________________Tecnologia___________________________________
INSERT INTO dbo.Tecnologia (NomeTecnologia)
SELECT v.Nome
FROM (VALUES ('C#'), ('Java'), ('Python'), ('SQL'),
             ('TypeScript'), ('JavaScript'), ('React'), ('Next.js')) v(Nome)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Tecnologia t WHERE t.NomeTecnologia = v.Nome);

-- __________________________________TipoMetrica__________________________________
INSERT INTO dbo.TipoMetrica (NomeMetrica)
SELECT v.Nome
FROM (VALUES ('Quantidade'), ('Qualidade'), ('Velocidade')) v(Nome)
WHERE NOT EXISTS (SELECT 1 FROM dbo.TipoMetrica t WHERE t.NomeMetrica = v.Nome);

-- __________________________________Workflow_____________________________________
-- Os ids 1, 2 e 3 correspondem ao switch do ModeloWorkflowSonar.Gerar
INSERT INTO dbo.Workflow (WorkflowId, NomeWorkflow)
SELECT v.Id, v.Nome
FROM (VALUES (1, 'Dotnet'), (2, 'Maven'), (3, 'Scan Action')) v(Id, Nome)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Workflow w WHERE w.WorkflowId = v.Id);
GO

-- =============================================================================
-- POPULACAO DE DADOS
-- =============================================================================

-- __________________________________Usuarios____________________________________
-- Tech Lead
IF NOT EXISTS (SELECT 1 FROM dbo.Usuario WHERE UsuarioId = 'B0000000-0000-0000-0000-000000000001')
    INSERT INTO dbo.Usuario (UsuarioId, NomeUsuario, EmailPessoal, DataAdmissao, TipoUsuarioId, CargoId, AtuacaoId)
    VALUES ('B0000000-0000-0000-0000-000000000001', 'Tech Lead Teste', 'tech.lead.teste@example.com',
        '20230101',
        (SELECT TipoUsuarioId FROM dbo.TipoUsuario WHERE NomeTipoUsuario = 'Tech Lead'),
        (SELECT CargoId FROM dbo.Cargo WHERE NomeCargo = 'Desenvolvedor Senior'),
        (SELECT AtuacaoId FROM dbo.Atuacao WHERE NomeAtuacao = 'Fullstack'));
GO

-- Colaboradores (Perfil de 1 a 5: quanto maior, melhor o desempenho gerado nas metricas)
IF OBJECT_ID('tempdb..#Colaboradores') IS NOT NULL DROP TABLE #Colaboradores;

CREATE TABLE #Colaboradores (
    Ordem    INT              NOT NULL PRIMARY KEY,
    UsuarioId UNIQUEIDENTIFIER NOT NULL,
    Nome     VARCHAR(50)      NOT NULL,
    Email    VARCHAR(100)     NOT NULL,
    EmailGit VARCHAR(100)     NOT NULL,
    Cargo    VARCHAR(30)      NOT NULL,
    Atuacao  VARCHAR(30)      NOT NULL,
    Perfil   INT              NOT NULL
);

INSERT INTO #Colaboradores (Ordem, UsuarioId, Nome, Email, EmailGit, Cargo, Atuacao, Perfil)
VALUES
 (1,  'B0000000-0000-0000-0000-000000000002', 'Colaborador Teste 1', 'colaborador1.teste@example.com', 'colaborador1.git@example.com',  'Desenvolvedor Junior', 'Backend',   3),
 (2,  'B0000000-0000-0000-0000-000000000003', 'Colaborador Teste 2', 'colaborador2.teste@example.com', 'colaborador2.git@example.com',  'Desenvolvedor Junior', 'Frontend',  2),
 (3,  'B0000000-0000-0000-0000-000000000004', 'Ana Souza',           'ana.souza.teste@example.com',    'ana.souza.git@example.com',     'Desenvolvedor Pleno',  'Backend',   4),
 (4,  'B0000000-0000-0000-0000-000000000005', 'Bruno Lima',          'bruno.lima.teste@example.com',   'bruno.lima.git@example.com',    'Estagiario',           'Frontend',  1),
 (5,  'B0000000-0000-0000-0000-000000000006', 'Carla Mendes',        'carla.mendes.teste@example.com', 'carla.mendes.git@example.com',  'Desenvolvedor Senior', 'Fullstack', 5),
 (6,  'B0000000-0000-0000-0000-000000000007', 'Diego Alves',         'diego.alves.teste@example.com',  'diego.alves.git@example.com',   'Desenvolvedor Pleno',  'Fullstack', 4),
 (7,  'B0000000-0000-0000-0000-000000000008', 'Elisa Rocha',         'elisa.rocha.teste@example.com',  'elisa.rocha.git@example.com',   'Desenvolvedor Junior', 'Backend',   3),
 (8,  'B0000000-0000-0000-0000-000000000009', 'Felipe Costa',        'felipe.costa.teste@example.com', 'felipe.costa.git@example.com',  'Estagiario',           'Backend',   2),
 (9,  'B0000000-0000-0000-0000-00000000000A', 'Gabriela Nunes',      'gabriela.nunes.teste@example.com','gabriela.nunes.git@example.com','Desenvolvedor Pleno',  'Frontend',  4),
 (10, 'B0000000-0000-0000-0000-00000000000B', 'Henrique Dias',       'henrique.dias.teste@example.com','henrique.dias.git@example.com', 'Desenvolvedor Junior', 'Fullstack', 3);

INSERT INTO dbo.Usuario (UsuarioId, NomeUsuario, EmailPessoal, DataAdmissao, TipoUsuarioId, CargoId, AtuacaoId)
SELECT c.UsuarioId, c.Nome, c.Email,
       DATEADD(MONTH, c.Ordem, CAST('20240101' AS DATETIME2)),
       (SELECT TipoUsuarioId FROM dbo.TipoUsuario WHERE NomeTipoUsuario = 'Colaborador'),
       (SELECT CargoId FROM dbo.Cargo WHERE NomeCargo = c.Cargo),
       (SELECT AtuacaoId FROM dbo.Atuacao WHERE NomeAtuacao = c.Atuacao)
FROM #Colaboradores c
WHERE NOT EXISTS (SELECT 1 FROM dbo.Usuario u WHERE u.UsuarioId = c.UsuarioId);

-- Define a senha "senha" em todos os usuarios, inclusive se ja existirem.
UPDATE dbo.Usuario
SET Senha = HASHBYTES('SHA2_256', 'senha')
WHERE UsuarioId = 'B0000000-0000-0000-0000-000000000001'
   OR UsuarioId IN (SELECT UsuarioId FROM #Colaboradores);
GO

-- _______________________________UsuarioEmailGit________________________________
INSERT INTO dbo.UsuarioEmailGit (UsuarioId, EmailGit)
SELECT c.UsuarioId, c.EmailGit
FROM #Colaboradores c
WHERE NOT EXISTS (SELECT 1 FROM dbo.UsuarioEmailGit e WHERE e.EmailGit = c.EmailGit);

-- Segundo e-mail git (redundancia) para alguns colaboradores
INSERT INTO dbo.UsuarioEmailGit (UsuarioId, EmailGit)
SELECT c.UsuarioId, REPLACE(c.EmailGit, '.git@', '.alt@')
FROM #Colaboradores c
WHERE c.Ordem IN (1, 3, 5)
  AND NOT EXISTS (SELECT 1 FROM dbo.UsuarioEmailGit e WHERE e.EmailGit = REPLACE(c.EmailGit, '.git@', '.alt@'));

-- _____________________________UsuarioGameficacao_______________________________
INSERT INTO dbo.UsuarioGameficacao (UsuarioId, ExperienciaTotal, Nivel)
SELECT x.UsuarioId, x.Experiencia,
       CASE WHEN 1 + x.Experiencia / 100 > 10 THEN 10 ELSE 1 + x.Experiencia / 100 END
FROM (
    SELECT c.UsuarioId, c.Perfil * 120 + c.Ordem * 15 AS Experiencia
    FROM #Colaboradores c
) x
WHERE NOT EXISTS (SELECT 1 FROM dbo.UsuarioGameficacao g WHERE g.UsuarioId = x.UsuarioId);

-- ______________________________UsuarioIdeToken_________________________________
-- O hash e apenas ilustrativo (SHA-256 de um texto fixo)
INSERT INTO dbo.UsuarioIdeToken (UsuarioId, NomeDispositivo, ApiKeyHash, UltimoUso)
SELECT c.UsuarioId,
       CONCAT('Notebook ', c.Nome),
       CONVERT(VARCHAR(64), HASHBYTES('SHA2_256', CONCAT('apikey-teste-', CONVERT(VARCHAR(36), c.UsuarioId))), 2),
       DATEADD(DAY, -c.Ordem, SYSUTCDATETIME())
FROM #Colaboradores c
WHERE c.Ordem <= 5
  AND NOT EXISTS (SELECT 1 FROM dbo.UsuarioIdeToken t WHERE t.UsuarioId = c.UsuarioId);
GO

-- __________________________________Projeto______________________________________
INSERT INTO dbo.Projeto (ProjetoId, NomeProjeto, Prazo, Autor, Descricao, LinkRepositorio, StatusProjetoId, TipoProjetoId)
SELECT v.ProjetoId, v.Nome, v.Prazo, v.Autor, v.Descricao, v.Link,
       (SELECT StatusProjetoId FROM dbo.StatusProjeto WHERE NomeStatusProjeto = v.Status),
       (SELECT TipoProjetoId FROM dbo.TipoProjeto WHERE NomeTipoProjeto = v.Tipo)
FROM (VALUES
    ('C0000000-0000-0000-0000-000000000001', 'Projeto Teste',        '20261231', 'B0000000-0000-0000-0000-000000000002',
        'Projeto de teste do sistema',          'https://example.com/skal4ble-projeto-teste', 'Em Andamento', 'Projeto Teste'),
    ('C0000000-0000-0000-0000-000000000002', 'API SkaL4ble',         '20270331', 'B0000000-0000-0000-0000-000000000001',
        'Back-end do SkaL4ble em ASP.NET Core', 'https://example.com/skal4ble-api',          'Em Andamento', 'API'),
    ('C0000000-0000-0000-0000-000000000003', 'Portal Web SkaL4ble',  '20270228', 'B0000000-0000-0000-0000-000000000001',
        'Front-end do SkaL4ble em Next.js',     'https://example.com/skal4ble-web',          'Em Andamento', 'Web'),
    ('C0000000-0000-0000-0000-000000000004', 'Servico de Metricas',  '20261220', 'B0000000-0000-0000-0000-000000000006',
        'Servico de metricas em Java/Maven',    'https://example.com/skal4ble-metricas',     'Em Andamento', 'API')
) v(ProjetoId, Nome, Prazo, Autor, Descricao, Link, Status, Tipo)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Projeto p WHERE p.ProjetoId = v.ProjetoId);

IF OBJECT_ID('tempdb..#Projetos') IS NOT NULL DROP TABLE #Projetos;
CREATE TABLE #Projetos (Idx INT NOT NULL PRIMARY KEY, ProjetoId UNIQUEIDENTIFIER NOT NULL);
INSERT INTO #Projetos (Idx, ProjetoId)
VALUES (1, 'C0000000-0000-0000-0000-000000000001'),
       (2, 'C0000000-0000-0000-0000-000000000002'),
       (3, 'C0000000-0000-0000-0000-000000000003'),
       (4, 'C0000000-0000-0000-0000-000000000004');

-- ________________________________ProjetoSonar__________________________________
-- O token e um texto ficticio: nao sera descriptografado com a chave real da API
INSERT INTO dbo.ProjetoSonar (ProjetoId, ChaveSonar, NomeSonar, Descricao, Origem, TokenSonarCriptografado, WorkflowId)
SELECT v.ProjetoId, v.Chave, v.Nome, v.Descricao, 'LOCAL', 'TOKEN-CRIPTOGRAFADO-DE-TESTE', v.WorkflowId
FROM (VALUES
    ('C0000000-0000-0000-0000-000000000001', 'skal4ble-projeto-teste', 'Projeto Teste',       'Analise do projeto de teste', 1),
    ('C0000000-0000-0000-0000-000000000002', 'skal4ble-api',           'API SkaL4ble',        'Analise do back-end',         1),
    ('C0000000-0000-0000-0000-000000000003', 'skal4ble-web',           'Portal Web SkaL4ble', 'Analise do front-end',        3),
    ('C0000000-0000-0000-0000-000000000004', 'skal4ble-metricas',      'Servico de Metricas', 'Analise do servico Maven',    2)
) v(ProjetoId, Chave, Nome, Descricao, WorkflowId)
WHERE NOT EXISTS (SELECT 1 FROM dbo.ProjetoSonar s WHERE s.ChaveSonar = v.Chave);

-- ________________________________ProjetoUsuario________________________________
-- Todos no projeto 1; nos demais, cerca de metade dos colaboradores
INSERT INTO dbo.ProjetoUsuario (ProjetoId, UsuarioId)
SELECT p.ProjetoId, c.UsuarioId
FROM #Colaboradores c
CROSS JOIN #Projetos p
WHERE (p.Idx = 1 OR (c.Ordem + p.Idx) % 2 = 0)
  AND NOT EXISTS (SELECT 1 FROM dbo.ProjetoUsuario pu WHERE pu.ProjetoId = p.ProjetoId AND pu.UsuarioId = c.UsuarioId);

-- ______________________________ProjetoTecnologia_______________________________
INSERT INTO dbo.ProjetoTecnologia (ProjetoId, TecnologiaId, PercentualCodigo, NumeroAtribuicoes, ValorAtribuicoes)
SELECT v.ProjetoId, t.TecnologiaId, v.Percentual,
       ABS(CHECKSUM(v.ProjetoId, t.TecnologiaId) % 30) + 10,
       (ABS(CHECKSUM(v.ProjetoId, t.TecnologiaId) % 30) + 10) * 70
FROM (VALUES
    ('C0000000-0000-0000-0000-000000000001', 'C#',         70),
    ('C0000000-0000-0000-0000-000000000001', 'SQL',        30),
    ('C0000000-0000-0000-0000-000000000002', 'C#',         75),
    ('C0000000-0000-0000-0000-000000000002', 'SQL',        25),
    ('C0000000-0000-0000-0000-000000000003', 'TypeScript', 60),
    ('C0000000-0000-0000-0000-000000000003', 'Next.js',    40),
    ('C0000000-0000-0000-0000-000000000004', 'Java',       85),
    ('C0000000-0000-0000-0000-000000000004', 'SQL',        15)
) v(ProjetoId, Tecnologia, Percentual)
JOIN dbo.Tecnologia t ON t.NomeTecnologia = v.Tecnologia
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.ProjetoTecnologia pt
    WHERE pt.ProjetoId = v.ProjetoId AND pt.TecnologiaId = t.TecnologiaId);
GO

-- ______________________________TecnologiaUsuario_______________________________
IF OBJECT_ID('tempdb..#AtuacaoTecnologia') IS NOT NULL DROP TABLE #AtuacaoTecnologia;
CREATE TABLE #AtuacaoTecnologia (Atuacao VARCHAR(30) NOT NULL, Tecnologia VARCHAR(50) NOT NULL);
INSERT INTO #AtuacaoTecnologia (Atuacao, Tecnologia)
VALUES ('Backend',   'C#'), ('Backend', 'Java'), ('Backend', 'SQL'), ('Backend', 'Python'),
       ('Frontend',  'TypeScript'), ('Frontend', 'JavaScript'), ('Frontend', 'React'), ('Frontend', 'Next.js'),
       ('Fullstack', 'C#'), ('Fullstack', 'SQL'), ('Fullstack', 'TypeScript'), ('Fullstack', 'React');

INSERT INTO dbo.TecnologiaUsuario (UsuarioId, TecnologiaId, AfinidadeMedia, NumeroAtribuicoes, ValorAtribuicoes)
SELECT x.UsuarioId, x.TecnologiaId, x.Afinidade, x.Numero, CAST(x.Numero * x.Afinidade AS DECIMAL(18,2))
FROM (
    SELECT c.UsuarioId, t.TecnologiaId,
           CAST(40 + c.Perfil * 10 + ABS(CHECKSUM(c.UsuarioId, t.TecnologiaId) % 10) AS DECIMAL(5,2)) AS Afinidade,
           c.Perfil * 3 + ABS(CHECKSUM(t.TecnologiaId, c.UsuarioId) % 5) AS Numero
    FROM #Colaboradores c
    JOIN #AtuacaoTecnologia a ON a.Atuacao = c.Atuacao
    JOIN dbo.Tecnologia t ON t.NomeTecnologia = a.Tecnologia
) x
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.TecnologiaUsuario tu
    WHERE tu.UsuarioId = x.UsuarioId AND tu.TecnologiaId = x.TecnologiaId);

-- ______________________________TipoTicketUsuario_______________________________
INSERT INTO dbo.TipoTicketUsuario (UsuarioId, TipoTicketId, AfinidadeMedia, ExperienciaTipoTicket, NivelTipoTicket, NumeroAtribuicoes, ValorAtribuicoes)
SELECT x.UsuarioId, x.TipoTicketId, x.Afinidade, x.Experiencia,
       CASE WHEN 1 + x.Experiencia / 100 > 10 THEN 10 ELSE 1 + x.Experiencia / 100 END,
       x.Numero,
       CAST(x.Numero * x.Afinidade AS DECIMAL(18,2))
FROM (
    SELECT c.UsuarioId, tt.TipoTicketId,
           CAST(40 + c.Perfil * 10 + ABS(CHECKSUM(c.UsuarioId, tt.TipoTicketId) % 10) AS DECIMAL(5,2)) AS Afinidade,
           c.Perfil * 80 + ABS(CHECKSUM(tt.TipoTicketId, c.UsuarioId) % 50) AS Experiencia,
           c.Perfil * 2 + ABS(CHECKSUM(c.UsuarioId, tt.TipoTicketId, 1) % 4) AS Numero
    FROM #Colaboradores c
    CROSS JOIN dbo.TipoTicket tt
) x
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.TipoTicketUsuario ttu
    WHERE ttu.UsuarioId = x.UsuarioId AND ttu.TipoTicketId = x.TipoTicketId);

-- ___________________________UsuarioProjetoTecnologia___________________________
INSERT INTO dbo.UsuarioProjetoTecnologia (ProjetoId, UsuarioId, TecnologiaId, LinhasAdicionadas, PontuacaoProjeto)
SELECT pu.ProjetoId, pu.UsuarioId, pt.TecnologiaId,
       500 + ABS(CHECKSUM(pu.UsuarioId, pt.ProjetoId, pt.TecnologiaId) % 4000),
       CAST(50 + ABS(CHECKSUM(pt.TecnologiaId, pu.UsuarioId) % 50) AS DECIMAL(5,2))
FROM dbo.ProjetoUsuario pu
JOIN dbo.ProjetoTecnologia pt ON pt.ProjetoId = pu.ProjetoId
JOIN dbo.TecnologiaUsuario tu ON tu.UsuarioId = pu.UsuarioId AND tu.TecnologiaId = pt.TecnologiaId
WHERE pu.UsuarioId IN (SELECT UsuarioId FROM #Colaboradores)
  AND NOT EXISTS (
    SELECT 1 FROM dbo.UsuarioProjetoTecnologia x
    WHERE x.ProjetoId = pu.ProjetoId AND x.UsuarioId = pu.UsuarioId AND x.TecnologiaId = pt.TecnologiaId);
GO

-- ____________HistoricoPontuacaoMetrica / ConsolidadoMetricaTecnologia__________
-- Para cada colaborador x tecnologia x tipo de metrica: 3 eventos que somam a pontuacao atual
IF OBJECT_ID('tempdb..#Pontos') IS NOT NULL DROP TABLE #Pontos;

SELECT tu.UsuarioId, tu.TecnologiaId, tm.TipoMetricaId,
       CAST(CASE WHEN b.Valor > 100 THEN 100 ELSE b.Valor END AS DECIMAL(5,2)) AS Pontuacao
INTO #Pontos
FROM dbo.TecnologiaUsuario tu
JOIN #Colaboradores c ON c.UsuarioId = tu.UsuarioId
CROSS JOIN dbo.TipoMetrica tm
CROSS APPLY (
    SELECT 40 + c.Perfil * 10 + ABS(CHECKSUM(tu.UsuarioId, tu.TecnologiaId, tm.TipoMetricaId) % 15) AS Valor
) b;

INSERT INTO dbo.HistoricoPontuacaoMetrica
    (UsuarioId, TecnologiaId, TipoMetricaId, IncrementoAnterior, ValorIncremento, OrigemEvento, Justificativa, DataRegistro)
SELECT p.UsuarioId, p.TecnologiaId, p.TipoMetricaId,
       CAST(p.Pontuacao * (e.N - 1) / 3 AS DECIMAL(5,2)),
       CAST(p.Pontuacao / 3 AS DECIMAL(5,2)),
       e.Origem,
       'Seed de teste',
       DATEADD(DAY, -(4 - e.N) * 20, GETDATE())
FROM #Pontos p
CROSS JOIN (VALUES (1, 'TICKET_CONCLUIDO'), (2, 'SONARQUBE'), (3, 'FECHAMENTO_TRIMESTRE')) e(N, Origem)
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.HistoricoPontuacaoMetrica h
    WHERE h.UsuarioId = p.UsuarioId AND h.TecnologiaId = p.TecnologiaId AND h.TipoMetricaId = p.TipoMetricaId);

INSERT INTO dbo.ConsolidadoMetricaTecnologia (UsuarioId, TecnologiaId, TipoMetricaId, PontuacaoAtual, TotalEventos)
SELECT p.UsuarioId, p.TecnologiaId, p.TipoMetricaId,
       CAST(p.Pontuacao * 2 / 3 AS DECIMAL(5,2)) + CAST(p.Pontuacao / 3 AS DECIMAL(5,2)),
       3
FROM #Pontos p
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.ConsolidadoMetricaTecnologia c
    WHERE c.UsuarioId = p.UsuarioId AND c.TecnologiaId = p.TecnologiaId AND c.TipoMetricaId = p.TipoMetricaId);
GO

-- __________________________________Tickets______________________________________
-- Tickets de teste originais
IF NOT EXISTS (SELECT 1 FROM dbo.Ticket WHERE NomeTicket = 'Ticket teste - Autor 0' AND ProjetoId = 'C0000000-0000-0000-0000-000000000001')
    INSERT INTO dbo.Ticket (NomeTicket, Prioridade, UsuarioResponsavel, ProjetoId, TipoTicketId, StatusTicketId)
    VALUES ('Ticket teste - Autor 0', 3, 'B0000000-0000-0000-0000-000000000002',
        'C0000000-0000-0000-0000-000000000001',
        (SELECT TipoTicketId FROM dbo.TipoTicket WHERE NomeTipoTicket = 'Backend'),
        (SELECT StatusTicketId FROM dbo.StatusTicket WHERE NomeStatusTicket = 'Pendente'));

IF NOT EXISTS (SELECT 1 FROM dbo.Ticket WHERE NomeTicket = 'Ticket teste - Autor 1' AND ProjetoId = 'C0000000-0000-0000-0000-000000000001')
    INSERT INTO dbo.Ticket (NomeTicket, Prioridade, UsuarioResponsavel, ProjetoId, TipoTicketId, StatusTicketId)
    VALUES ('Ticket teste - Autor 1', 2, 'B0000000-0000-0000-0000-000000000003',
        'C0000000-0000-0000-0000-000000000001',
        (SELECT TipoTicketId FROM dbo.TipoTicket WHERE NomeTipoTicket = 'Frontend'),
        (SELECT StatusTicketId FROM dbo.StatusTicket WHERE NomeStatusTicket = 'Em Andamento'));

-- 4 tickets por colaborador no trimestre atual (Prioridade: 3 = alta, 2 = media, 1 = baixa)
INSERT INTO dbo.Ticket (NomeTicket, Prioridade, DataCriacao, DataPrazo, DataEntrega, UsuarioResponsavel, ProjetoId, TipoTicketId, StatusTicketId)
SELECT CONCAT('Ticket seed - ', c.Nome, ' - ', t.K),
       t.Prioridade,
       t.Criacao,
       CASE WHEN t.K = 3 AND c.Ordem % 2 = 0 THEN '20261215' ELSE t.Prazo END,
       t.Entrega,
       c.UsuarioId,
       p.ProjetoId,
       (SELECT TipoTicketId FROM dbo.TipoTicket WHERE NomeTipoTicket = t.Tipo),
       (SELECT StatusTicketId FROM dbo.StatusTicket WHERE NomeStatusTicket = t.Status)
FROM #Colaboradores c
JOIN #Projetos p ON p.Idx = (c.Ordem % 4) + 1
CROSS JOIN (VALUES
    (1, 3, 'Backend',        'Concluido',    '20261005', '20261020', '20261018'),
    (2, 2, 'Frontend',       'Concluido',    '20261012', '20261105', '20261109'),
    (3, 1, 'Docker',         'Em Andamento', '20261102', '20261120', NULL),
    (4, 2, 'Banco de Dados', 'Pendente',     '20261120', '20261220', NULL)
) t(K, Prioridade, Tipo, Status, Criacao, Prazo, Entrega)
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.Ticket x
    WHERE x.NomeTicket = CONCAT('Ticket seed - ', c.Nome, ' - ', t.K) AND x.ProjetoId = p.ProjetoId);
GO

-- _______________________________TicketUsuario__________________________________
-- Tickets de teste originais
IF NOT EXISTS (
    SELECT 1 FROM dbo.TicketUsuario tu JOIN dbo.Ticket t ON t.TicketId = tu.TicketId
    WHERE t.NomeTicket = 'Ticket teste - Autor 0' AND t.ProjetoId = 'C0000000-0000-0000-0000-000000000001'
      AND tu.UsuarioId = 'B0000000-0000-0000-0000-000000000002'
)
    INSERT INTO dbo.TicketUsuario (TicketId, UsuarioId, Autor)
    SELECT TicketId, 'B0000000-0000-0000-0000-000000000002', 0 FROM dbo.Ticket
    WHERE NomeTicket = 'Ticket teste - Autor 0' AND ProjetoId = 'C0000000-0000-0000-0000-000000000001';

IF NOT EXISTS (
    SELECT 1 FROM dbo.TicketUsuario tu JOIN dbo.Ticket t ON t.TicketId = tu.TicketId
    WHERE t.NomeTicket = 'Ticket teste - Autor 1' AND t.ProjetoId = 'C0000000-0000-0000-0000-000000000001'
      AND tu.UsuarioId = 'B0000000-0000-0000-0000-000000000003'
)
    INSERT INTO dbo.TicketUsuario (TicketId, UsuarioId, Autor)
    SELECT TicketId, 'B0000000-0000-0000-0000-000000000003', 1 FROM dbo.Ticket
    WHERE NomeTicket = 'Ticket teste - Autor 1' AND ProjetoId = 'C0000000-0000-0000-0000-000000000001';

-- Autor de cada ticket seed
INSERT INTO dbo.TicketUsuario (TicketId, UsuarioId, Autor)
SELECT t.TicketId, t.UsuarioResponsavel, 1
FROM dbo.Ticket t
WHERE t.NomeTicket LIKE 'Ticket seed - %'
  AND t.UsuarioResponsavel IS NOT NULL
  AND NOT EXISTS (
    SELECT 1 FROM dbo.TicketUsuario tu
    WHERE tu.TicketId = t.TicketId AND tu.UsuarioId = t.UsuarioResponsavel);

-- Contribuinte (proximo colaborador da lista) nos tickets de numero 1
INSERT INTO dbo.TicketUsuario (TicketId, UsuarioId, Autor)
SELECT t.TicketId, c2.UsuarioId, 0
FROM dbo.Ticket t
JOIN #Colaboradores c  ON c.UsuarioId = t.UsuarioResponsavel
JOIN #Colaboradores c2 ON c2.Ordem = (c.Ordem % 10) + 1
WHERE t.NomeTicket LIKE 'Ticket seed - % - 1'
  AND NOT EXISTS (
    SELECT 1 FROM dbo.TicketUsuario tu
    WHERE tu.TicketId = t.TicketId AND tu.UsuarioId = c2.UsuarioId);
GO

-- =============================================================================
-- METRICAS: FuncionarioMetrica (trimestre atual) e Log_FuncionarioMetrica (historico)
-- =============================================================================
IF OBJECT_ID('tempdb..#Periodos') IS NOT NULL DROP TABLE #Periodos;

SELECT v.N,
       DATEADD(QUARTER, v.N, CAST('20250401' AS DATETIME2)) AS PeriodoInicio,
       DATEADD(NANOSECOND, -100, DATEADD(QUARTER, v.N + 1, CAST('20250401' AS DATETIME2))) AS PeriodoFim
INTO #Periodos
FROM (VALUES (0), (1), (2), (3), (4), (5), (6)) v(N);

IF OBJECT_ID('tempdb..#Metricas') IS NOT NULL DROP TABLE #Metricas;

SELECT
    s.UsuarioId, s.N, s.PeriodoInicio, s.PeriodoFim,
    k2.Atribuidos                     AS TicketsAtribuidos,
    k1.TC                             AS TicketsConcluidos,
    k2.Alta                           AS TicketsAltaConcluidos,
    k2.Media                          AS TicketsMediaConcluidos,
    k2.Baixa                          AS TicketsBaixaConcluidos,
    CAST(k2.Alta * 3 + k2.Media * 2 + k2.Baixa AS DECIMAL(18,2)) AS PontosQuantidade,
    k4.NotaQtd                        AS NotaQuantidade,
    k2.ComPrazo                       AS TicketsComPrazo,
    k4.NoPrazo                        AS TicketsConcluidosNoPrazo,
    k3.Atrasados                      AS TicketsConcluidosAtrasados,
    k3.AbertosAtrasados               AS TicketsAbertosAtrasados,
    k4.DiasAtraso                     AS DiasAtrasoAcumulados,
    k3.DiasSem                        AS DiasSemAtividade,
    k4.NotaVel                        AS NotaVelocidade,
    CAST(k4.Sonar AS DECIMAL(5,2))    AS QualidadeSonar,
    CAST(k5.Manut AS DECIMAL(5,2))    AS QualidadeManutencao,
    CAST(k5.Conf  AS DECIMAL(5,2))    AS QualidadeConfiabilidade,
    CAST(k5.Seg   AS DECIMAL(5,2))    AS QualidadeSeguranca,
    (100 - k5.Manut) / 3              AS IssuesManutencao,
    (100 - k5.Conf)  / 3              AS IssuesConfiabilidade,
    (100 - k5.Seg)   / 3              AS IssuesSeguranca
INTO #Metricas
FROM (
    SELECT c.UsuarioId, c.Perfil, per.N, per.PeriodoInicio, per.PeriodoFim,
           ABS(CHECKSUM(c.UsuarioId, per.N, 1) % 100) AS R1,
           ABS(CHECKSUM(c.UsuarioId, per.N, 2) % 100) AS R2,
           ABS(CHECKSUM(c.UsuarioId, per.N, 3) % 100) AS R3,
           ABS(CHECKSUM(c.UsuarioId, per.N, 4) % 100) AS R4
    FROM #Colaboradores c
    CROSS JOIN #Periodos per
) s
-- tickets concluidos (o trimestre atual tem 2/3 do volume)
CROSS APPLY (SELECT (6 + s.Perfil * 3 + s.R1 % 5) * CASE WHEN s.N = 6 THEN 2 ELSE 3 END / 3 AS TC) k1
-- atribuidos, distribuicao por prioridade e tickets com prazo
CROSS APPLY (SELECT k1.TC + s.R2 % 4                           AS Atribuidos,
                    k1.TC * 20 / 100                           AS Alta,
                    k1.TC * 45 / 100                           AS Media,
                    k1.TC - k1.TC * 20 / 100 - k1.TC * 45 / 100 AS Baixa,
                    k1.TC - k1.TC / 10                         AS ComPrazo) k2
-- atrasos e inatividade (perfil menor = mais atrasos)
CROSS APPLY (SELECT k2.ComPrazo * (6 - s.Perfil) / 10          AS Atrasados,
                    s.R3 % (7 - s.Perfil)                      AS AbertosAtrasados,
                    s.R4 % (2 + (6 - s.Perfil) * 2)            AS DiasSem) k3
-- notas
CROSS APPLY (SELECT k2.ComPrazo - k3.Atrasados                 AS NoPrazo,
                    k3.Atrasados * 2 + k3.AbertosAtrasados * 3 + s.R1 % 3 AS DiasAtraso,
                    CAST(40 + s.Perfil * 8 + s.R2 % 15 AS DECIMAL(5,2))   AS NotaQtd,
                    CAST(CASE WHEN 100 - (k3.Atrasados * 4 + k3.AbertosAtrasados * 5 + k3.DiasSem) < 0
                              THEN 0
                              ELSE 100 - (k3.Atrasados * 4 + k3.AbertosAtrasados * 5 + k3.DiasSem)
                         END AS DECIMAL(5,2))                             AS NotaVel,
                    45 + s.Perfil * 8 + s.R3 % 10                         AS Sonar) k4
-- qualidade por dimensao (valores sempre entre 0 e 100)
CROSS APPLY (SELECT k4.Sonar - 3 + s.R2 % 7                    AS Manut,
                    k4.Sonar - 4 + s.R4 % 9                    AS Conf,
                    k4.Sonar - 6 + s.R1 % 13                   AS Seg) k5;

-- Historico: trimestres fechados (N = 0..5), 6 linhas por colaborador
INSERT INTO dbo.Log_FuncionarioMetrica
    (UsuarioId, PeriodoInicio, PeriodoFim,
     NotaQuantidade, NotaVelocidade, NotaQualidade,
     TicketsAtribuidos, TicketsConcluidos,
     TicketsAltaConcluidos, TicketsMediaConcluidos, TicketsBaixaConcluidos,
     PontosQuantidade,
     TicketsComPrazo, TicketsConcluidosNoPrazo, TicketsConcluidosAtrasados, TicketsAbertosAtrasados,
     DiasAtrasoAcumulados, DiasSemAtividade,
     QualidadeSonar, QualidadeManutencao, QualidadeConfiabilidade, QualidadeSeguranca,
     IssuesManutencao, IssuesConfiabilidade, IssuesSeguranca,
     DataQualidadeSonar, DataFechamento)
SELECT m.UsuarioId, m.PeriodoInicio, m.PeriodoFim,
       m.NotaQuantidade, m.NotaVelocidade, m.QualidadeSonar,
       m.TicketsAtribuidos, m.TicketsConcluidos,
       m.TicketsAltaConcluidos, m.TicketsMediaConcluidos, m.TicketsBaixaConcluidos,
       m.PontosQuantidade,
       m.TicketsComPrazo, m.TicketsConcluidosNoPrazo, m.TicketsConcluidosAtrasados, m.TicketsAbertosAtrasados,
       m.DiasAtrasoAcumulados, m.DiasSemAtividade,
       m.QualidadeSonar, m.QualidadeManutencao, m.QualidadeConfiabilidade, m.QualidadeSeguranca,
       m.IssuesManutencao, m.IssuesConfiabilidade, m.IssuesSeguranca,
       DATEADD(DAY, -3, m.PeriodoFim),
       CAST(DATEADD(DAY, 1, CAST(m.PeriodoFim AS DATE)) AS DATETIME2)
FROM #Metricas m
WHERE m.N < 6
  AND NOT EXISTS (
    SELECT 1 FROM dbo.Log_FuncionarioMetrica l
    WHERE l.UsuarioId = m.UsuarioId AND l.PeriodoInicio = m.PeriodoInicio AND l.PeriodoFim = m.PeriodoFim);

-- Trimestre atual (N = 6) para o Tech Lead + todos os colaboradores
INSERT INTO dbo.FuncionarioMetrica
(
    UsuarioId, PeriodoInicio, PeriodoFim,
    TicketsAtribuidos, TicketsConcluidos,
    TicketsAltaConcluidos, TicketsMediaConcluidos, TicketsBaixaConcluidos,
    PontosQuantidade, NotaQuantidade,
    TicketsComPrazo, TicketsConcluidosNoPrazo, TicketsConcluidosAtrasados, TicketsAbertosAtrasados,
    DiasAtrasoAcumulados, DiasSemAtividade, NotaVelocidade,
    QualidadeSonar, QualidadeManutencao, QualidadeConfiabilidade, QualidadeSeguranca,
    IssuesManutencao, IssuesConfiabilidade, IssuesSeguranca,
    DataUltimaQualidadeSonar, UltimaAtividade
)
SELECT v.UsuarioId, v.PeriodoInicio, v.PeriodoFim,
       v.TicketsAtribuidos, v.TicketsConcluidos,
       v.TicketsAltaConcluidos, v.TicketsMediaConcluidos, v.TicketsBaixaConcluidos,
       v.PontosQuantidade, v.NotaQuantidade,
       v.TicketsComPrazo, v.TicketsConcluidosNoPrazo, v.TicketsConcluidosAtrasados, v.TicketsAbertosAtrasados,
       v.DiasAtrasoAcumulados, v.DiasSemAtividade, v.NotaVelocidade,
       v.QualidadeSonar, v.QualidadeManutencao, v.QualidadeConfiabilidade, v.QualidadeSeguranca,
       v.IssuesManutencao, v.IssuesConfiabilidade, v.IssuesSeguranca,
       v.DataUltimaQualidadeSonar, v.UltimaAtividade
FROM (
    -- 1. Tech Lead Teste (Alta entrega e excelente qualidade)
    SELECT 'B0000000-0000-0000-0000-000000000001' AS UsuarioId,
           CAST('2026-10-01 00:00:00' AS DATETIME2) AS PeriodoInicio,
           CAST('2026-12-31 23:59:59.9999999' AS DATETIME2) AS PeriodoFim,
           22 AS TicketsAtribuidos, 20 AS TicketsConcluidos,
           8 AS TicketsAltaConcluidos, 9 AS TicketsMediaConcluidos, 3 AS TicketsBaixaConcluidos,
           CAST(45.00 AS DECIMAL(18,2)) AS PontosQuantidade, CAST(92.50 AS DECIMAL(5,2)) AS NotaQuantidade,
           18 AS TicketsComPrazo, 17 AS TicketsConcluidosNoPrazo, 1 AS TicketsConcluidosAtrasados, 0 AS TicketsAbertosAtrasados,
           2 AS DiasAtrasoAcumulados, 0 AS DiasSemAtividade, CAST(94.00 AS DECIMAL(5,2)) AS NotaVelocidade,
           CAST(93.50 AS DECIMAL(5,2)) AS QualidadeSonar, CAST(95.00 AS DECIMAL(5,2)) AS QualidadeManutencao,
           CAST(92.00 AS DECIMAL(5,2)) AS QualidadeConfiabilidade, CAST(94.00 AS DECIMAL(5,2)) AS QualidadeSeguranca,
           1 AS IssuesManutencao, 2 AS IssuesConfiabilidade, 1 AS IssuesSeguranca,
           DATEADD(DAY, -1, SYSUTCDATETIME()) AS DataUltimaQualidadeSonar, SYSUTCDATETIME() AS UltimaAtividade
    UNION ALL
    -- 2..11. Colaboradores calculados a partir de #Metricas (N = 6)
    SELECT m.UsuarioId, m.PeriodoInicio, m.PeriodoFim,
           m.TicketsAtribuidos, m.TicketsConcluidos,
           m.TicketsAltaConcluidos, m.TicketsMediaConcluidos, m.TicketsBaixaConcluidos,
           m.PontosQuantidade, m.NotaQuantidade,
           m.TicketsComPrazo, m.TicketsConcluidosNoPrazo, m.TicketsConcluidosAtrasados, m.TicketsAbertosAtrasados,
           m.DiasAtrasoAcumulados, m.DiasSemAtividade, m.NotaVelocidade,
           m.QualidadeSonar, m.QualidadeManutencao, m.QualidadeConfiabilidade, m.QualidadeSeguranca,
           m.IssuesManutencao, m.IssuesConfiabilidade, m.IssuesSeguranca,
           DATEADD(DAY, -1, SYSUTCDATETIME()), SYSUTCDATETIME()
    FROM #Metricas m
    WHERE m.N = 6
) v
WHERE NOT EXISTS (SELECT 1 FROM dbo.FuncionarioMetrica f WHERE f.UsuarioId = v.UsuarioId);

DROP TABLE #Metricas;
DROP TABLE #Periodos;
DROP TABLE #Pontos;
DROP TABLE #AtuacaoTecnologia;
DROP TABLE #Projetos;
DROP TABLE #Colaboradores;
GO

-- =============================================================================
-- TRILHAS DE TREINAMENTO
-- =============================================================================

DECLARE @Trilhas TABLE
(
    Area VARCHAR(100) NOT NULL,
    Nome VARCHAR(100) NOT NULL,
    Descricao VARCHAR(MAX) NOT NULL,
    Nivel INT NOT NULL
);

INSERT INTO @Trilhas (Area, Nome, Descricao, Nivel)
VALUES
('Backend', 'Backend - Execução profissional', 'Refinamento de código, contratos, validações, erros e padrões de manutenção.', 1),
('Backend', 'Backend - Qualidade e previsibilidade', 'Testes, logs, paginação, idempotência e configuração por ambiente.', 2),
('Backend', 'Backend - Autonomia técnica', 'Persistência, transações, autorização, integração e diagnóstico.', 3),
('Backend', 'Backend - Engenharia aplicada', 'Arquitetura limpa, performance, cache, retry, timeout e filas.', 4),
('Backend', 'Backend - Integração e confiabilidade', 'Mensageria, eventos, outbox, cache distribuído e observabilidade.', 5),
('Backend', 'Backend - Arquitetura aplicada', 'Microsserviços, sagas, consistência eventual e evolução de contratos.', 6),
('Backend', 'Backend - Sistemas distribuídos avançados', 'Replicação, consenso, quórum, failover, multi-região e chaos engineering.', 7),
('Backend', 'Backend - Escala e plataformas', 'Plataformas internas, service mesh, SLOs, capacity planning e autoscaling.', 8),
('Backend', 'Backend - Estratégia arquitetural', 'Arquitetura corporativa, governança, riscos e gestão de dívida técnica.', 9),
('Backend', 'Backend - Sistemas críticos e inovação', 'Alta disponibilidade, modernização, decisões irreversíveis e referência técnica.', 10),

('Frontend', 'Frontend - Execução profissional', 'Componentização, acessibilidade, estado, padrões visuais e manutenção.', 1),
('Frontend', 'Frontend - Qualidade e previsibilidade', 'Testes, contratos, tratamento de estados, erros e documentação.', 2),
('Frontend', 'Frontend - Autonomia técnica', 'Arquitetura de componentes, integração, performance e diagnóstico.', 3),
('Frontend', 'Frontend - Engenharia aplicada', 'Renderização, cache, otimização, segurança e testes de carga introdutórios.', 4),
('Frontend', 'Frontend - Integração e confiabilidade', 'Observabilidade, resiliência, filas de interface e aplicações offline.', 5),
('Frontend', 'Frontend - Arquitetura aplicada', 'Design systems, modularização, microfrontends e evolução de contratos.', 6),
('Frontend', 'Frontend - Sistemas distribuídos de interface', 'Sincronização, colaboração em tempo real, replicação e consistência.', 7),
('Frontend', 'Frontend - Plataformas de experiência digital', 'Plataformas frontend, telemetria, performance em escala e autosserviço.', 8),
('Frontend', 'Frontend - Estratégia de produto digital', 'Governança de design systems, arquitetura corporativa e acessibilidade.', 9),
('Frontend', 'Frontend - Experiências críticas e inovação', 'Aplicações críticas, inovação de interação e liderança técnica.', 10),

('Banco de Dados', 'Banco de Dados - Modelagem profissional', 'Modelagem refinada, integridade, nomenclatura e manutenção segura.', 1),
('Banco de Dados', 'Banco de Dados - Consultas e índices', 'Consultas, índices, planos de execução e previsibilidade.', 2),
('Banco de Dados', 'Banco de Dados - Transações e persistência', 'Transações, concorrência, isolamento, migrations e rollback.', 3),
('Banco de Dados', 'Banco de Dados - Performance aplicada', 'Otimização, particionamento, cache e testes de carga.', 4),
('Banco de Dados', 'Banco de Dados - Integração e confiabilidade', 'Replicação, backup, restore, CDC e observabilidade.', 5),
('Banco de Dados', 'Banco de Dados - Arquitetura de dados', 'Polyglot persistence, consistência, eventos e evolução de schemas.', 6),
('Banco de Dados', 'Banco de Dados - Distribuição avançada', 'Sharding, quórum, replicação multi-região e bancos distribuídos.', 7),
('Banco de Dados', 'Banco de Dados - Plataformas de dados', 'Data platforms, governança operacional, capacidade e custos.', 8),
('Banco de Dados', 'Banco de Dados - Estratégia corporativa', 'Governança, catálogo, qualidade, segurança e arquitetura corporativa.', 9),
('Banco de Dados', 'Banco de Dados - Sistemas críticos de dados', 'Continuidade, recuperação extrema, inovação e decisões de longo prazo.', 10),

('Docker', 'Docker - Containers profissionais', 'Imagens, volumes, redes, configuração e práticas de manutenção.', 1),
('Docker', 'Docker - Qualidade e segurança de imagens', 'Builds reproduzíveis, scanning, secrets e políticas de execução.', 2),
('Docker', 'Docker - Integração com aplicações', 'CI/CD, ambientes, health checks, logs e diagnóstico.', 3),
('Docker', 'Docker - Plataforma aplicada', 'Orquestração introdutória, deploy, rollback, cache e resiliência.', 4),
('Docker', 'Docker - Entrega e confiabilidade', 'Pipelines, observabilidade, autoscaling e recuperação de falhas.', 5),
('Docker', 'Docker - Kubernetes e arquitetura', 'Kubernetes, ingress, operadores, service discovery e políticas.', 6),
('Docker', 'Docker - Escala distribuída', 'Multi-cluster, service mesh, multi-região e chaos engineering.', 7),
('Docker', 'Docker - Plataforma interna', 'Internal developer platform, golden paths, SLOs e capacidade.', 8),
('Docker', 'Docker - Estratégia de infraestrutura', 'Governança, segurança, custos, multi-cloud e arquitetura corporativa.', 9),
('Docker', 'Docker - Plataforma crítica e inovação', 'Alta disponibilidade, modernização, padrões internos e inovação.', 10);

INSERT INTO dbo.TrilhaTreinamento
    (NomeTrilha, Descricao, Nivel, Ativa)
SELECT
    t.Nome,
    t.Descricao,
    t.Nivel,
    1
FROM @Trilhas t
WHERE NOT EXISTS
(
    SELECT 1
    FROM dbo.TrilhaTreinamento existente
    WHERE existente.NomeTrilha = t.Nome
);

INSERT INTO dbo.TrilhaTreinamentoTipoTicket
    (TrilhaTreinamentoId, TipoTicketId, Ordem, Obrigatoria)
SELECT
    trilha.TrilhaTreinamentoId,
    tipo.TipoTicketId,
    1,
    1
FROM @Trilhas t
INNER JOIN dbo.TrilhaTreinamento trilha
    ON trilha.NomeTrilha = t.Nome
INNER JOIN dbo.TipoTicket tipo
    ON tipo.NomeTipoTicket = t.Area
WHERE NOT EXISTS
(
    SELECT 1
    FROM dbo.TrilhaTreinamentoTipoTicket vinculo
    WHERE vinculo.TrilhaTreinamentoId = trilha.TrilhaTreinamentoId
      AND vinculo.TipoTicketId = tipo.TipoTicketId
);
GO
