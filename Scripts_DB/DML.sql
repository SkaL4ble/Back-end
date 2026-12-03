USE master;
GO

IF EXISTS (SELECT name FROM sys.databases WHERE name = N'SkaL4ble')
BEGIN
    ALTER DATABASE SkaL4ble SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE SkaL4ble;
END
GO

CREATE DATABASE SkaL4ble;
GO

USE SkaL4ble;
GO

-- =============================================================================
-- TABELAS DE DOMINIO
-- =============================================================================

CREATE TABLE TipoUsuario (
    TipoUsuarioId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(),
    NomeTipoUsuario VARCHAR(30) NOT NULL,
    CONSTRAINT PK_TipoUsuario PRIMARY KEY (TipoUsuarioId),
    CONSTRAINT UQ_TipoUsuario_Nome UNIQUE (NomeTipoUsuario)
);
GO

CREATE TABLE Cargo (
    CargoId INT IDENTITY(1,1) NOT NULL,
    NomeCargo VARCHAR(30) NOT NULL,
    CONSTRAINT PK_Cargo PRIMARY KEY (CargoId),
    CONSTRAINT UQ_Cargo_Nome UNIQUE (NomeCargo)
);
GO

CREATE TABLE Atuacao (
    AtuacaoId INT IDENTITY(1,1) NOT NULL,
    NomeAtuacao VARCHAR(30) NOT NULL,
    CONSTRAINT PK_Atuacao PRIMARY KEY (AtuacaoId),
    CONSTRAINT UQ_Atuacao_Nome UNIQUE (NomeAtuacao)
);
GO

CREATE TABLE Tecnologia (
    TecnologiaId INT IDENTITY(1,1) NOT NULL,
    NomeTecnologia VARCHAR(50) NOT NULL,
    CONSTRAINT PK_Tecnologia PRIMARY KEY (TecnologiaId),
    CONSTRAINT UQ_Tecnologia_Nome UNIQUE (NomeTecnologia)
);
GO

CREATE TABLE TipoProjeto (
    TipoProjetoId INT IDENTITY(1,1) NOT NULL,
    NomeTipoProjeto VARCHAR(30) NOT NULL,
    CONSTRAINT PK_TipoProjeto PRIMARY KEY (TipoProjetoId),
    CONSTRAINT UQ_TipoProjeto_Nome UNIQUE (NomeTipoProjeto)
);
GO

CREATE TABLE StatusProjeto (
    StatusProjetoId INT IDENTITY(1,1) NOT NULL,
    NomeStatusProjeto VARCHAR(30) NOT NULL,
    CONSTRAINT PK_StatusProjeto PRIMARY KEY (StatusProjetoId),
    CONSTRAINT UQ_StatusProjeto_Nome UNIQUE (NomeStatusProjeto)
);
GO

CREATE TABLE TipoTicket (
    TipoTicketId INT IDENTITY(1,1) NOT NULL,
    NomeTipoTicket VARCHAR(30) NOT NULL,
    CONSTRAINT PK_TipoTicket PRIMARY KEY (TipoTicketId),
    CONSTRAINT UQ_TipoTicket_Nome UNIQUE (NomeTipoTicket)
);
GO

CREATE TABLE StatusTicket (
    StatusTicketId INT IDENTITY(1,1) NOT NULL,
    NomeStatusTicket VARCHAR(30) NOT NULL,
    CONSTRAINT PK_StatusTicket PRIMARY KEY (StatusTicketId),
    CONSTRAINT UQ_StatusTicket_Nome UNIQUE (NomeStatusTicket)
);
GO

CREATE TABLE TipoMetrica (
    TipoMetricaId INT IDENTITY(1,1) NOT NULL,
    NomeMetrica VARCHAR(50) NOT NULL,
    CONSTRAINT PK_TipoMetrica PRIMARY KEY (TipoMetricaId),
    CONSTRAINT UQ_TipoMetrica_Nome UNIQUE (NomeMetrica)
);
GO

CREATE TABLE AptoEnsinar (
    AptoEnsinarId INT IDENTITY(1,1) NOT NULL,
    Apto BIT NOT NULL DEFAULT 0,
    CONSTRAINT PK_AptoEnsinar PRIMARY KEY (AptoEnsinarId)
);
GO

-- =============================================================================
-- TABELAS PRINCIPAIS
-- =============================================================================

CREATE TABLE Workflow (
    WorkflowId INT NOT NULL,
    NomeWorkflow VARCHAR(30) NULL,
    CONSTRAINT PK_Workflow PRIMARY KEY (WorkflowId),
    CONSTRAINT UQ_Workflow_Nome UNIQUE (NomeWorkflow)
);
GO

CREATE TABLE Usuario (
    UsuarioId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(),
    NomeUsuario VARCHAR(50) NOT NULL,
    EmailPessoal VARCHAR(100) NOT NULL,
    Senha VARBINARY(MAX) NULL,
    DataAdmissao DATETIME2 NULL,
    Imagem VARBINARY(MAX) NULL,
    Ativo BIT NOT NULL DEFAULT 1,
    TipoUsuarioId UNIQUEIDENTIFIER NOT NULL,
    CargoId INT NOT NULL,
    AtuacaoId INT NOT NULL,
    CONSTRAINT PK_Usuario PRIMARY KEY (UsuarioId),
    CONSTRAINT UQ_Usuario_EmailPessoal UNIQUE (EmailPessoal),
    CONSTRAINT FK_Usuario_TipoUsuario FOREIGN KEY (TipoUsuarioId)
        REFERENCES TipoUsuario (TipoUsuarioId),
    CONSTRAINT FK_Usuario_Cargo FOREIGN KEY (CargoId)
        REFERENCES Cargo (CargoId),
    CONSTRAINT FK_Usuario_Atuacao FOREIGN KEY (AtuacaoId)
        REFERENCES Atuacao (AtuacaoId)
);
GO

CREATE TABLE UsuarioGameficacao (
    UsuarioId UNIQUEIDENTIFIER NOT NULL,
    ExperienciaTotal INT NOT NULL DEFAULT 0,
    Nivel INT NOT NULL DEFAULT 1,
    DataAtualizacao DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_UsuarioGameficacao PRIMARY KEY (UsuarioId),
    CONSTRAINT FK_UsuarioGameficacao_Usuario FOREIGN KEY (UsuarioId)
        REFERENCES Usuario (UsuarioId) ON DELETE CASCADE,
    CONSTRAINT CK_UsuarioGameficacao_Experiencia CHECK (ExperienciaTotal >= 0),
    CONSTRAINT CK_UsuarioGameficacao_Nivel CHECK (Nivel BETWEEN 1 AND 10)
);
GO

CREATE TABLE TokenRedefinicaoSenha (
    TokenRedefinicaoSenhaId INT IDENTITY(1,1) NOT NULL,
    UsuarioId UNIQUEIDENTIFIER NOT NULL,
    TokenHash VARCHAR(255) NOT NULL,
    ExpiraEm DATETIME2 NOT NULL,
    Utilizado BIT NOT NULL DEFAULT 0,
    CONSTRAINT PK_TokenRedefinicaoSenha PRIMARY KEY (TokenRedefinicaoSenhaId),
    CONSTRAINT UQ_TokenRedefinicaoSenha_TokenHash UNIQUE (TokenHash),
    CONSTRAINT FK_TokenRedefinicaoSenha_Usuario FOREIGN KEY (UsuarioId)
        REFERENCES Usuario (UsuarioId)
);
GO

CREATE INDEX IX_TokenRedefinicaoSenha_UsuarioId -- Agiliza a localizacao de tokens associados
    ON TokenRedefinicaoSenha (UsuarioId);
GO

CREATE TABLE Projeto (
    ProjetoId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(),
    NomeProjeto VARCHAR(50) NOT NULL,
    Prazo DATETIME2 NULL,
    Autor UNIQUEIDENTIFIER NOT NULL,
    Descricao VARCHAR(MAX) NULL,
    LinkRepositorio VARCHAR(150) NOT NULL,
    Ativo BIT NOT NULL DEFAULT 1,
    StatusProjetoId INT NOT NULL,
    TipoProjetoId INT NOT NULL,
    DataCriacao DATETIME2 NULL DEFAULT GETDATE(),
    CONSTRAINT PK_Projeto PRIMARY KEY (ProjetoId),
    CONSTRAINT UQ_Projeto_LinkRepositorio UNIQUE (LinkRepositorio),
    CONSTRAINT FK_Projeto_StatusProjeto FOREIGN KEY (StatusProjetoId)
        REFERENCES StatusProjeto (StatusProjetoId),
    CONSTRAINT FK_Projeto_Autor FOREIGN KEY (Autor)
        REFERENCES Usuario (UsuarioId),
    CONSTRAINT FK_Projeto_TipoProjeto FOREIGN KEY (TipoProjetoId)
        REFERENCES TipoProjeto (TipoProjetoId)
);
GO

CREATE TABLE ProjetoSonar (
    ProjetoSonarId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(),
    ProjetoId UNIQUEIDENTIFIER NOT NULL,
    ChaveSonar VARCHAR(400) NOT NULL,
    NomeSonar VARCHAR(255) NOT NULL,
    Descricao VARCHAR(500) NULL,
    Origem VARCHAR(10) NOT NULL,
    TokenSonarCriptografado VARCHAR(MAX) NOT NULL,
    DataCriacao DATETIME NOT NULL DEFAULT GETUTCDATE(),
    WorkflowId INT NOT NULL DEFAULT 1,
    CONSTRAINT PK_ProjetoSonar PRIMARY KEY (ProjetoSonarId),
    CONSTRAINT UQ_ProjetoSonar_ChaveSonar UNIQUE (ChaveSonar),
    CONSTRAINT FK_ProjetoSonar_Projeto FOREIGN KEY (ProjetoId)
        REFERENCES Projeto (ProjetoId),
    CONSTRAINT CK_ProjetoSonar_Origem CHECK (Origem = 'REMOTO' OR Origem = 'LOCAL')
);
GO

CREATE TABLE Ticket (
    TicketId INT IDENTITY(1,1) NOT NULL,
    NomeTicket VARCHAR(125) NOT NULL,
    Prioridade INT NOT NULL DEFAULT 1,
    DataCriacao DATETIME2 NOT NULL DEFAULT GETDATE(),
    DataPrazo DATETIME2 NULL,
    DataEntrega DATETIME2 NULL,
    Ativo BIT NOT NULL DEFAULT 1,
    UsuarioResponsavel UNIQUEIDENTIFIER NULL,
    ProjetoId UNIQUEIDENTIFIER NOT NULL,
    TipoTicketId INT NOT NULL,
    StatusTicketId INT NOT NULL,
    ExperienciaGamificacao INT NOT NULL DEFAULT 0,
    PontuacaoGamificacao DECIMAL(5,2) NOT NULL DEFAULT 0,
    GamificacaoAplicada BIT NOT NULL DEFAULT 0,
    CONSTRAINT PK_Ticket PRIMARY KEY (TicketId),
    CONSTRAINT FK_Ticket_UsuarioResponsavel FOREIGN KEY (UsuarioResponsavel)
        REFERENCES Usuario (UsuarioId),
    CONSTRAINT FK_Ticket_Projeto FOREIGN KEY (ProjetoId)
        REFERENCES Projeto (ProjetoId),
    CONSTRAINT FK_Ticket_TipoTicket FOREIGN KEY (TipoTicketId)
        REFERENCES TipoTicket (TipoTicketId),
    CONSTRAINT FK_Ticket_StatusTicket FOREIGN KEY (StatusTicketId)
        REFERENCES StatusTicket (StatusTicketId)
);
GO

-- 1. Tabela de Métricas de Quantidade
CREATE TABLE MetricaQuantidade
(
    UsuarioId UNIQUEIDENTIFIER NOT NULL,

    TicketsAtribuidos INT NOT NULL DEFAULT 0,
    TicketsConcluidos INT NOT NULL DEFAULT 0,
    TicketsAltaConcluidos INT NOT NULL DEFAULT 0,
    TicketsMediaConcluidos INT NOT NULL DEFAULT 0,
    TicketsBaixaConcluidos INT NOT NULL DEFAULT 0,
    PontosQuantidade DECIMAL(18,2) NOT NULL DEFAULT 0,

    CONSTRAINT PK_MetricaQuantidade
        PRIMARY KEY (UsuarioId),

    CONSTRAINT FK_MetricaQuantidade_Usuario
        FOREIGN KEY (UsuarioId)
        REFERENCES Usuario(UsuarioId)
        ON DELETE CASCADE
);
GO

-- 2. Tabela de Métricas de Velocidade
CREATE TABLE MetricaVelocidade
(
    UsuarioId UNIQUEIDENTIFIER NOT NULL,

    TicketsComPrazo INT NOT NULL DEFAULT 0,
    TicketsConcluidosNoPrazo INT NOT NULL DEFAULT 0,
    TicketsConcluidosAtrasados INT NOT NULL DEFAULT 0,
    TicketsAbertosAtrasados INT NOT NULL DEFAULT 0,
    DiasAtrasoAcumulados INT NOT NULL DEFAULT 0,
    DiasSemAtividade INT NOT NULL DEFAULT 0,

    CONSTRAINT PK_MetricaVelocidade
        PRIMARY KEY (UsuarioId),

    CONSTRAINT FK_MetricaVelocidade_Usuario
        FOREIGN KEY (UsuarioId)
        REFERENCES Usuario(UsuarioId)
        ON DELETE CASCADE
);
GO

-- 3. Tabela de Métricas de Qualidade
CREATE TABLE MetricaQualidade
(
    UsuarioId UNIQUEIDENTIFIER NOT NULL,

    QualidadeManutencao DECIMAL(5,2) NOT NULL DEFAULT 0,
    QualidadeConfiabilidade DECIMAL(5,2) NOT NULL DEFAULT 0,
    QualidadeSeguranca DECIMAL(5,2) NOT NULL DEFAULT 0,

    IssuesManutencao INT NOT NULL DEFAULT 0,
    IssuesConfiabilidade INT NOT NULL DEFAULT 0,
    IssuesSeguranca INT NOT NULL DEFAULT 0,

    DataUltimaQualidadeSonar DATETIME2 NULL,

    CONSTRAINT PK_MetricaQualidade
        PRIMARY KEY (UsuarioId),

    CONSTRAINT FK_MetricaQualidade_Usuario
        FOREIGN KEY (UsuarioId)
        REFERENCES Usuario(UsuarioId)
        ON DELETE CASCADE,

    CONSTRAINT CK_MetricaQualidade_Notas
        CHECK
        (
            QualidadeManutencao BETWEEN 0 AND 100
            AND QualidadeConfiabilidade BETWEEN 0 AND 100
            AND QualidadeSeguranca BETWEEN 0 AND 100
        )
);
GO

-- 4. Tabela Consolidada de Notas do Funcionário
CREATE TABLE FuncionarioMetrica
(
    UsuarioId UNIQUEIDENTIFIER NOT NULL,

    -- Chaves estrangeiras para as tabelas específicas
    MetricaQuantidadeId UNIQUEIDENTIFIER NOT NULL,
    MetricaVelocidadeId UNIQUEIDENTIFIER NOT NULL,
    MetricaQualidadeId UNIQUEIDENTIFIER NOT NULL,

    PeriodoInicio DATETIME2 NOT NULL,
    PeriodoFim DATETIME2 NOT NULL,

    -- Notas consolidadas dos 3 pilares
    NotaQuantidade DECIMAL(5,2) NOT NULL DEFAULT 0,
    NotaVelocidade DECIMAL(5,2) NOT NULL DEFAULT 100,
    QualidadeSonar DECIMAL(5,2) NOT NULL DEFAULT 0,

    UltimaAtividade DATETIME2 NULL,
    DataAtualizacao DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),

    CONSTRAINT PK_FuncionarioMetrica
        PRIMARY KEY (UsuarioId),

    CONSTRAINT FK_FuncionarioMetrica_Usuario
        FOREIGN KEY (UsuarioId)
        REFERENCES Usuario(UsuarioId)
        ON DELETE CASCADE,

    CONSTRAINT FK_FuncionarioMetrica_MetricaQuantidade
        FOREIGN KEY (MetricaQuantidadeId)
        REFERENCES MetricaQuantidade(UsuarioId)
        ON DELETE NO ACTION,

    CONSTRAINT FK_FuncionarioMetrica_MetricaVelocidade
        FOREIGN KEY (MetricaVelocidadeId)
        REFERENCES MetricaVelocidade(UsuarioId)
        ON DELETE NO ACTION,

    CONSTRAINT FK_FuncionarioMetrica_MetricaQualidade
        FOREIGN KEY (MetricaQualidadeId)
        REFERENCES MetricaQualidade(UsuarioId)
        ON DELETE NO ACTION,

    CONSTRAINT CK_FuncionarioMetrica_Notas
        CHECK
        (
            NotaQuantidade BETWEEN 0 AND 100
            AND NotaVelocidade BETWEEN 0 AND 100
            AND QualidadeSonar BETWEEN 0 AND 100
        ),

    CONSTRAINT CK_FuncionarioMetrica_Periodo
        CHECK (PeriodoFim >= PeriodoInicio)
);
GO

-- 1. Histórico de Métricas de Quantidade
CREATE TABLE Log_MetricaQuantidade (
    Log_MetricaQuantidadeId BIGINT IDENTITY(1,1) NOT NULL,
    TicketsAtribuidos INT NOT NULL DEFAULT 0,
    TicketsConcluidos INT NOT NULL DEFAULT 0,
    TicketsAltaConcluidos INT NOT NULL DEFAULT 0,
    TicketsMediaConcluidos INT NOT NULL DEFAULT 0,
    TicketsBaixaConcluidos INT NOT NULL DEFAULT 0,
    PontosQuantidade DECIMAL(18,2) NOT NULL DEFAULT 0,

    CONSTRAINT PK_Log_MetricaQuantidade PRIMARY KEY (Log_MetricaQuantidadeId)
);
GO

-- 2. Histórico de Métricas de Velocidade
CREATE TABLE Log_MetricaVelocidade (
    Log_MetricaVelocidadeId BIGINT IDENTITY(1,1) NOT NULL,
    TicketsComPrazo INT NOT NULL DEFAULT 0,
    TicketsConcluidosNoPrazo INT NOT NULL DEFAULT 0,
    TicketsConcluidosAtrasados INT NOT NULL DEFAULT 0,
    TicketsAbertosAtrasados INT NOT NULL DEFAULT 0,
    DiasAtrasoAcumulados INT NOT NULL DEFAULT 0,
    DiasSemAtividade INT NOT NULL DEFAULT 0,

    CONSTRAINT PK_Log_MetricaVelocidade PRIMARY KEY (Log_MetricaVelocidadeId)
);
GO

-- 3. Histórico de Métricas de Qualidade
CREATE TABLE Log_MetricaQualidade (
    Log_MetricaQualidadeId BIGINT IDENTITY(1,1) NOT NULL,
    QualidadeManutencao DECIMAL(5,2) NOT NULL DEFAULT 0,
    QualidadeConfiabilidade DECIMAL(5,2) NOT NULL DEFAULT 0,
    QualidadeSeguranca DECIMAL(5,2) NOT NULL DEFAULT 0,
    IssuesManutencao INT NOT NULL DEFAULT 0,
    IssuesConfiabilidade INT NOT NULL DEFAULT 0,
    IssuesSeguranca INT NOT NULL DEFAULT 0,
    DataQualidadeSonar DATETIME2 NULL,

    CONSTRAINT PK_Log_MetricaQualidade PRIMARY KEY (Log_MetricaQualidadeId),
    CONSTRAINT CK_Log_MetricaQualidade_Notas CHECK (
        QualidadeManutencao BETWEEN 0 AND 100
        AND QualidadeConfiabilidade BETWEEN 0 AND 100
        AND QualidadeSeguranca BETWEEN 0 AND 100
    )
);
GO

-- 4. Tabela Consolidada de Histórico do Funcionário
CREATE TABLE Log_FuncionarioMetrica (
    Log_FuncionarioMetricaId BIGINT IDENTITY(1,1) NOT NULL,
    UsuarioId UNIQUEIDENTIFIER NOT NULL,

    Log_MetricaQuantidadeId BIGINT NOT NULL,
    Log_MetricaVelocidadeId BIGINT NOT NULL,
    Log_MetricaQualidadeId BIGINT NOT NULL,

    PeriodoInicio DATETIME2 NOT NULL,
    PeriodoFim DATETIME2 NOT NULL,

    NotaQuantidade DECIMAL(5,2) NOT NULL,
    NotaVelocidade DECIMAL(5,2) NOT NULL,
    NotaQualidade DECIMAL(5,2) NOT NULL,

    DataFechamento DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),

    CONSTRAINT PK_Log_FuncionarioMetrica PRIMARY KEY (Log_FuncionarioMetricaId),
    CONSTRAINT FK_Log_FuncionarioMetrica_Usuario FOREIGN KEY (UsuarioId)
        REFERENCES Usuario (UsuarioId) ON DELETE CASCADE,
    CONSTRAINT FK_Log_FuncionarioMetrica_Quantidade FOREIGN KEY (Log_MetricaQuantidadeId)
        REFERENCES Log_MetricaQuantidade (Log_MetricaQuantidadeId) ON DELETE NO ACTION,
    CONSTRAINT FK_Log_FuncionarioMetrica_Velocidade FOREIGN KEY (Log_MetricaVelocidadeId)
        REFERENCES Log_MetricaVelocidade (Log_MetricaVelocidadeId) ON DELETE NO ACTION,
    CONSTRAINT FK_Log_FuncionarioMetrica_Qualidade FOREIGN KEY (Log_MetricaQualidadeId)
        REFERENCES Log_MetricaQualidade (Log_MetricaQualidadeId) ON DELETE NO ACTION,
    CONSTRAINT UQ_Log_FuncionarioMetrica_Periodo UNIQUE (UsuarioId, PeriodoInicio, PeriodoFim),
    CONSTRAINT CK_Log_FuncionarioMetrica_Notas CHECK (
        NotaQuantidade BETWEEN 0 AND 100
        AND NotaVelocidade BETWEEN 0 AND 100
        AND NotaQualidade BETWEEN 0 AND 100
    ),
    CONSTRAINT CK_Log_FuncionarioMetrica_Periodo CHECK (PeriodoFim >= PeriodoInicio)
);
GO

-- REDUNDANCIA DE GIT
CREATE TABLE UsuarioEmailGit (
    UsuarioEmailGitId INT IDENTITY(1,1) NOT NULL,
    UsuarioId UNIQUEIDENTIFIER NOT NULL,
    EmailGit VARCHAR(100) NOT NULL,
    Ativo BIT NOT NULL DEFAULT 1,
    CONSTRAINT PK_UsuarioEmailGit PRIMARY KEY (UsuarioEmailGitId),
    CONSTRAINT UQ_UsuarioEmailGit_Email UNIQUE (EmailGit),
    CONSTRAINT FK_UsuarioEmailGit_Usuario FOREIGN KEY (UsuarioId)
        REFERENCES Usuario (UsuarioId) ON DELETE CASCADE
);
GO

-- REDUNDANCIA DE IDE
CREATE TABLE UsuarioIdeToken (
    TokenId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(),
    UsuarioId UNIQUEIDENTIFIER NOT NULL,
    NomeDispositivo VARCHAR(100) NOT NULL,
    ApiKeyHash VARCHAR(255) NOT NULL,
    UltimoUso DATETIME2 NULL,
    Ativo BIT NOT NULL DEFAULT 1,
    CONSTRAINT PK_UsuarioIdeToken PRIMARY KEY (TokenId),
    CONSTRAINT FK_UsuarioIdeToken_Usuario FOREIGN KEY (UsuarioId)
        REFERENCES Usuario (UsuarioId) ON DELETE CASCADE
);
GO

-- HISTORICO DE INCREMENTOS DAS METRICAS
CREATE TABLE HistoricoPontuacaoMetrica (
    HistoricoId BIGINT IDENTITY(1,1) NOT NULL,
    UsuarioId UNIQUEIDENTIFIER NOT NULL,
    TecnologiaId INT NOT NULL,
    TipoMetricaId INT NOT NULL,
    IncrementoAnterior DECIMAL(5,2) NOT NULL,
    ValorIncremento DECIMAL(5,2) NOT NULL,
    OrigemEvento VARCHAR(50) NOT NULL,
    Justificativa VARCHAR(MAX) NULL,
    DataRegistro DATETIME2 NOT NULL DEFAULT GETDATE(),
    CONSTRAINT PK_HistoricoPontuacaoMetrica PRIMARY KEY (HistoricoId),
    CONSTRAINT FK_HistPont_Usuario FOREIGN KEY (UsuarioId)
        REFERENCES Usuario (UsuarioId) ON DELETE CASCADE,
    CONSTRAINT FK_HistPont_Tecnologia FOREIGN KEY (TecnologiaId)
        REFERENCES Tecnologia (TecnologiaId),
    CONSTRAINT FK_HistPont_TipoMetrica FOREIGN KEY (TipoMetricaId)
        REFERENCES TipoMetrica (TipoMetricaId)
);
GO

-- MEDIA DAS METRICAS
CREATE TABLE ConsolidadoMetricaTecnologia (
    ConsolidadoId INT IDENTITY(1,1) NOT NULL,
    UsuarioId UNIQUEIDENTIFIER NOT NULL,
    TecnologiaId INT NOT NULL,
    TipoMetricaId INT NOT NULL,
    PontuacaoAtual DECIMAL(5,2) NOT NULL DEFAULT 0.00,
    TotalEventos INT NOT NULL DEFAULT 0,
    UltimaAtualizacao DATETIME2 NOT NULL DEFAULT GETDATE(),
    CONSTRAINT PK_ConsolidadoMetricaTecnologia PRIMARY KEY (ConsolidadoId),
    CONSTRAINT FK_ConsTec_Usuario FOREIGN KEY (UsuarioId)
        REFERENCES Usuario (UsuarioId) ON DELETE CASCADE,
    CONSTRAINT FK_ConsTec_Tecnologia FOREIGN KEY (TecnologiaId)
        REFERENCES Tecnologia (TecnologiaId) ON DELETE CASCADE,
    CONSTRAINT FK_ConsTec_TipoMetrica FOREIGN KEY (TipoMetricaId)
        REFERENCES TipoMetrica (TipoMetricaId),
    CONSTRAINT UQ_Usuario_Tecnologia_Metrica UNIQUE (UsuarioId, TecnologiaId, TipoMetricaId)
);
GO

-- TRILHAS DE TREINAMENTO
CREATE TABLE TrilhaTreinamento (
    TrilhaTreinamentoId INT IDENTITY(1,1) NOT NULL,
    NomeTrilha VARCHAR(100) NOT NULL,
    Descricao VARCHAR(MAX) NULL,
    Nivel INT NOT NULL DEFAULT 1,
    Ativa BIT NOT NULL DEFAULT 1,
    CONSTRAINT PK_TrilhaTreinamento PRIMARY KEY (TrilhaTreinamentoId),
    CONSTRAINT UQ_TrilhaTreinamento_Nome UNIQUE (NomeTrilha),
    CONSTRAINT CK_TrilhaTreinamento_Nivel CHECK (Nivel BETWEEN 1 AND 10)
);
GO

-- =============================================================================
-- TABELAS INTERMEDIARIAS
-- =============================================================================

CREATE TABLE ProjetoTecnologia (
    ProjetoId UNIQUEIDENTIFIER NOT NULL,
    TecnologiaId INT NOT NULL,
    PercentualCodigo DECIMAL(5,2) NOT NULL DEFAULT 0,
    NumeroAtribuicoes INT NOT NULL DEFAULT 0,
    ValorAtribuicoes BIGINT NOT NULL DEFAULT 0,
    CONSTRAINT PK_ProjetoTecnologia PRIMARY KEY (ProjetoId, TecnologiaId),
    CONSTRAINT FK_ProjetoTecnologia_Projeto FOREIGN KEY (ProjetoId)
        REFERENCES Projeto (ProjetoId) ON DELETE CASCADE,
    CONSTRAINT FK_ProjetoTecnologia_Tecnologia FOREIGN KEY (TecnologiaId)
        REFERENCES Tecnologia (TecnologiaId) ON DELETE CASCADE,
    CONSTRAINT CK_ProjetoTecnologia_Percentual CHECK (PercentualCodigo >= 0 AND PercentualCodigo <= 100),
    CONSTRAINT CK_ProjetoTecnologia_Atribuicoes CHECK (NumeroAtribuicoes >= 0 AND ValorAtribuicoes >= 0)
);
GO

CREATE TABLE TecnologiaUsuario (
    UsuarioId UNIQUEIDENTIFIER NOT NULL,
    TecnologiaId INT NOT NULL,
    AfinidadeMedia DECIMAL(5,2) NOT NULL DEFAULT 0,
    NumeroAtribuicoes INT NOT NULL DEFAULT 0,
    ValorAtribuicoes DECIMAL(18,2) NOT NULL DEFAULT 0,
    DataUltimaAtualizacao DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_TecnologiaUsuario PRIMARY KEY (UsuarioId, TecnologiaId),
    CONSTRAINT FK_TecnologiaUsuario_Usuario FOREIGN KEY (UsuarioId)
        REFERENCES Usuario (UsuarioId) ON DELETE CASCADE,
    CONSTRAINT FK_TecnologiaUsuario_Tecnologia FOREIGN KEY (TecnologiaId)
        REFERENCES Tecnologia (TecnologiaId) ON DELETE CASCADE,
    CONSTRAINT CK_TecnologiaUsuario_Afinidade CHECK (AfinidadeMedia >= 0 AND AfinidadeMedia <= 100),
    CONSTRAINT CK_TecnologiaUsuario_Atribuicoes CHECK (NumeroAtribuicoes >= 0 AND ValorAtribuicoes >= 0)
);
GO

CREATE TABLE TipoTicketUsuario (
    UsuarioId UNIQUEIDENTIFIER NOT NULL,
    TipoTicketId INT NOT NULL,
    AfinidadeMedia DECIMAL(5,2) NOT NULL DEFAULT 0,
    ExperienciaTipoTicket INT NOT NULL DEFAULT 0,
    NivelTipoTicket INT NOT NULL DEFAULT 1,
    NumeroAtribuicoes INT NOT NULL DEFAULT 0,
    ValorAtribuicoes DECIMAL(18,2) NOT NULL DEFAULT 0,
    DataAtualizacao DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_TipoTicketUsuario PRIMARY KEY (UsuarioId, TipoTicketId),
    CONSTRAINT FK_TipoTicketUsuario_Usuario FOREIGN KEY (UsuarioId)
        REFERENCES Usuario (UsuarioId) ON DELETE CASCADE,
    CONSTRAINT FK_TipoTicketUsuario_TipoTicket FOREIGN KEY (TipoTicketId)
        REFERENCES TipoTicket (TipoTicketId) ON DELETE CASCADE,
    CONSTRAINT CK_TipoTicketUsuario_Afinidade CHECK (AfinidadeMedia >= 0 AND AfinidadeMedia <= 100),
    CONSTRAINT CK_TipoTicketUsuario_Experiencia CHECK (ExperienciaTipoTicket >= 0),
    CONSTRAINT CK_TipoTicketUsuario_Nivel CHECK (NivelTipoTicket BETWEEN 1 AND 10),
    CONSTRAINT CK_TipoTicketUsuario_Atribuicoes CHECK (NumeroAtribuicoes >= 0 AND ValorAtribuicoes >= 0)
);
GO

CREATE TABLE ProjetoUsuario (
    ProjetoId UNIQUEIDENTIFIER NOT NULL,
    UsuarioId UNIQUEIDENTIFIER NOT NULL,
    CONSTRAINT PK_ProjetoUsuario PRIMARY KEY (ProjetoId, UsuarioId),
    CONSTRAINT FK_ProjetoUsuario_Projeto FOREIGN KEY (ProjetoId)
        REFERENCES Projeto (ProjetoId) ON DELETE CASCADE,
    CONSTRAINT FK_ProjetoUsuario_Usuario FOREIGN KEY (UsuarioId)
        REFERENCES Usuario (UsuarioId) ON DELETE CASCADE
);
GO

CREATE TABLE TicketUsuario (
    TicketId INT NOT NULL,
    UsuarioId UNIQUEIDENTIFIER NOT NULL,
    Autor BIT NOT NULL DEFAULT 1, -- 1 PARA AUTOR, 0 PARA CONTRIBUINTE
    CONSTRAINT PK_TicketColaboradores PRIMARY KEY (TicketId, UsuarioId),
    CONSTRAINT FK_TicketUsuario_Ticket FOREIGN KEY (TicketId)
        REFERENCES Ticket (TicketId) ON DELETE CASCADE,
    CONSTRAINT FK_TicketUsuario_Usuario FOREIGN KEY (UsuarioId)
        REFERENCES Usuario (UsuarioId) ON DELETE CASCADE
);
GO

CREATE TABLE UsuarioProjetoTecnologia (
    ProjetoId UNIQUEIDENTIFIER NOT NULL,
    UsuarioId UNIQUEIDENTIFIER NOT NULL,
    TecnologiaId INT NOT NULL,
    LinhasAdicionadas BIGINT NOT NULL DEFAULT 0,
    PontuacaoProjeto DECIMAL(5,2) NOT NULL DEFAULT 0,
    DataUltimaParticipacao DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_UsuarioProjetoTecnologia PRIMARY KEY (ProjetoId, UsuarioId, TecnologiaId),
    CONSTRAINT FK_UsuarioProjetoTecnologia_Projeto FOREIGN KEY (ProjetoId)
        REFERENCES Projeto (ProjetoId) ON DELETE CASCADE,
    CONSTRAINT FK_UsuarioProjetoTecnologia_Usuario FOREIGN KEY (UsuarioId)
        REFERENCES Usuario (UsuarioId) ON DELETE CASCADE,
    CONSTRAINT FK_UsuarioProjetoTecnologia_Tecnologia FOREIGN KEY (TecnologiaId)
        REFERENCES Tecnologia (TecnologiaId) ON DELETE CASCADE,
    CONSTRAINT CK_UsuarioProjetoTecnologia_Linhas CHECK (LinhasAdicionadas >= 0),
    CONSTRAINT CK_UsuarioProjetoTecnologia_Pontuacao CHECK (PontuacaoProjeto >= 0 AND PontuacaoProjeto <= 100)
);
GO

CREATE TABLE TrilhaTreinamentoTecnologia (
    TrilhaTreinamentoId INT NOT NULL,
    TecnologiaId INT NOT NULL,
    Ordem INT NOT NULL DEFAULT 1,
    Obrigatoria BIT NOT NULL DEFAULT 1,
    CONSTRAINT PK_TrilhaTreinamentoTecnologia PRIMARY KEY (TrilhaTreinamentoId, TecnologiaId),
    CONSTRAINT FK_TrilhaTreinamentoTecnologia_TrilhaTreinamento FOREIGN KEY (TrilhaTreinamentoId)
        REFERENCES TrilhaTreinamento (TrilhaTreinamentoId) ON DELETE CASCADE,
    CONSTRAINT FK_TrilhaTreinamentoTecnologia_Tecnologia FOREIGN KEY (TecnologiaId)
        REFERENCES Tecnologia (TecnologiaId) ON DELETE CASCADE,
    CONSTRAINT CK_TrilhaTreinamentoTecnologia_Ordem CHECK (Ordem >= 1)
);
GO

CREATE TABLE TrilhaTreinamentoTipoTicket (
    TrilhaTreinamentoId INT NOT NULL,
    TipoTicketId INT NOT NULL,
    Ordem INT NOT NULL DEFAULT 1,
    Obrigatoria BIT NOT NULL DEFAULT 1,
    CONSTRAINT PK_TrilhaTreinamentoTipoTicket PRIMARY KEY (TrilhaTreinamentoId, TipoTicketId),
    CONSTRAINT FK_TrilhaTreinamentoTipoTicket_TrilhaTreinamento FOREIGN KEY (TrilhaTreinamentoId)
        REFERENCES TrilhaTreinamento (TrilhaTreinamentoId) ON DELETE CASCADE,
    CONSTRAINT FK_TrilhaTreinamentoTipoTicket_TipoTicket FOREIGN KEY (TipoTicketId)
        REFERENCES TipoTicket (TipoTicketId) ON DELETE CASCADE,
    CONSTRAINT CK_TrilhaTreinamentoTipoTicket_Ordem CHECK (Ordem >= 1)
);
GO

-- =============================================================================
-- TRIGGERS
-- =============================================================================

-- INATIVA O PROJETO E SEUS TICKETS CORRESPONDENTES
CREATE TRIGGER TR_Projeto_SoftDeleteCascade
ON Projeto
INSTEAD OF DELETE
AS
BEGIN
    SET NOCOUNT ON;

    -- Inativa os tickets
    UPDATE t
    SET t.Ativo = 0
    FROM Ticket t
    INNER JOIN deleted d ON t.ProjetoId = d.ProjetoId;

    -- Inativa os projetos
    UPDATE p
    SET p.Ativo = 0
    FROM Projeto p
    INNER JOIN deleted d ON p.ProjetoId = d.ProjetoId;
END;
GO

-- INATIVA O USUARIO E DESATRELA SEUS TICKETS CORRESPONDENTES
CREATE OR ALTER TRIGGER TR_Usuario_SoftDeleteCascade
ON Usuario
INSTEAD OF DELETE
AS
BEGIN
    SET NOCOUNT ON;

    -- Desatrela os tickets
    UPDATE t
    SET t.UsuarioResponsavel = NULL
    FROM Ticket t
    INNER JOIN deleted d ON t.UsuarioResponsavel = d.UsuarioId
    WHERE t.DataEntrega IS NULL;

    -- Inativa o usuario
    UPDATE u
    SET u.Ativo = 0
    FROM Usuario u
    INNER JOIN deleted d ON u.UsuarioId = d.UsuarioId;
END;
GO