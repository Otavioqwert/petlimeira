-- Banco de dados do sistema Pet Limeira
-- Compatível com MySQL 8.x e MariaDB

CREATE DATABASE IF NOT EXISTS petlimeira
  CHARACTER SET utf8mb4
  COLLATE utf8mb4_unicode_ci;

USE petlimeira;

CREATE TABLE IF NOT EXISTS clientes (
    id_cliente BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
    nome VARCHAR(150) NOT NULL,
    cpf VARCHAR(14) NULL,
    telefone VARCHAR(25) NULL,
    email VARCHAR(150) NULL,
    endereco VARCHAR(255) NULL,
    observacoes TEXT NULL,
    ativo TINYINT(1) NOT NULL DEFAULT 1,
    criado_em DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    atualizado_em DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    PRIMARY KEY (id_cliente),
    UNIQUE KEY uk_clientes_cpf (cpf),
    KEY ix_clientes_nome (nome)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS fornecedores (
    id_fornecedor BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
    razao_social VARCHAR(180) NOT NULL,
    nome_fantasia VARCHAR(150) NULL,
    cnpj VARCHAR(18) NULL,
    telefone VARCHAR(25) NULL,
    email VARCHAR(150) NULL,
    endereco VARCHAR(255) NULL,
    contato VARCHAR(120) NULL,
    ativo TINYINT(1) NOT NULL DEFAULT 1,
    criado_em DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    atualizado_em DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    PRIMARY KEY (id_fornecedor),
    UNIQUE KEY uk_fornecedores_cnpj (cnpj),
    KEY ix_fornecedores_nome (razao_social)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS pets (
    id_pet BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
    id_cliente BIGINT UNSIGNED NOT NULL,
    nome VARCHAR(120) NOT NULL,
    especie VARCHAR(50) NOT NULL,
    raca VARCHAR(100) NULL,
    sexo CHAR(1) NULL,
    data_nascimento DATE NULL,
    peso DECIMAL(6,2) NULL,
    cor VARCHAR(80) NULL,
    observacoes TEXT NULL,
    ativo TINYINT(1) NOT NULL DEFAULT 1,
    criado_em DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    atualizado_em DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    PRIMARY KEY (id_pet),
    KEY ix_pets_nome (nome),
    KEY ix_pets_cliente (id_cliente),
    CONSTRAINT fk_pets_cliente FOREIGN KEY (id_cliente) REFERENCES clientes (id_cliente)
        ON UPDATE CASCADE ON DELETE RESTRICT
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS produtos (
    id_produto BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
    id_fornecedor BIGINT UNSIGNED NULL,
    nome VARCHAR(160) NOT NULL,
    categoria VARCHAR(80) NULL,
    codigo_barras VARCHAR(50) NULL,
    unidade VARCHAR(20) NOT NULL DEFAULT 'UN',
    estoque DECIMAL(10,3) NOT NULL DEFAULT 0,
    estoque_minimo DECIMAL(10,3) NOT NULL DEFAULT 0,
    preco_custo DECIMAL(12,2) NOT NULL DEFAULT 0,
    preco_venda DECIMAL(12,2) NOT NULL DEFAULT 0,
    observacoes TEXT NULL,
    ativo TINYINT(1) NOT NULL DEFAULT 1,
    criado_em DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    atualizado_em DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    PRIMARY KEY (id_produto),
    UNIQUE KEY uk_produtos_codigo_barras (codigo_barras),
    KEY ix_produtos_nome (nome),
    KEY ix_produtos_fornecedor (id_fornecedor),
    CONSTRAINT fk_produtos_fornecedor FOREIGN KEY (id_fornecedor) REFERENCES fornecedores (id_fornecedor)
        ON UPDATE CASCADE ON DELETE SET NULL
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS servicos (
    id_servico BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
    nome VARCHAR(150) NOT NULL,
    descricao TEXT NULL,
    duracao_minutos SMALLINT UNSIGNED NULL,
    preco DECIMAL(12,2) NOT NULL DEFAULT 0,
    ativo TINYINT(1) NOT NULL DEFAULT 1,
    criado_em DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    atualizado_em DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    PRIMARY KEY (id_servico),
    KEY ix_servicos_nome (nome)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS funcionarios (
    id_funcionario BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
    nome VARCHAR(150) NOT NULL,
    cpf VARCHAR(14) NULL,
    cargo VARCHAR(100) NULL,
    telefone VARCHAR(25) NULL,
    email VARCHAR(150) NULL,
    ativo TINYINT(1) NOT NULL DEFAULT 1,
    criado_em DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    atualizado_em DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    PRIMARY KEY (id_funcionario),
    UNIQUE KEY uk_funcionarios_cpf (cpf),
    KEY ix_funcionarios_nome (nome)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS agendamentos (
    id_agendamento BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
    id_pet BIGINT UNSIGNED NOT NULL,
    id_cliente BIGINT UNSIGNED NOT NULL,
    id_servico BIGINT UNSIGNED NULL,
    id_funcionario BIGINT UNSIGNED NULL,
    data_hora DATETIME NOT NULL,
    status VARCHAR(30) NOT NULL DEFAULT 'Agendado',
    valor DECIMAL(12,2) NOT NULL DEFAULT 0,
    observacoes TEXT NULL,
    criado_em DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    atualizado_em DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    PRIMARY KEY (id_agendamento),
    KEY ix_agendamentos_data (data_hora),
    KEY ix_agendamentos_status (status),
    KEY ix_agendamentos_pet (id_pet),
    CONSTRAINT fk_agendamentos_pet FOREIGN KEY (id_pet) REFERENCES pets (id_pet)
        ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT fk_agendamentos_cliente FOREIGN KEY (id_cliente) REFERENCES clientes (id_cliente)
        ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT fk_agendamentos_servico FOREIGN KEY (id_servico) REFERENCES servicos (id_servico)
        ON UPDATE CASCADE ON DELETE SET NULL,
    CONSTRAINT fk_agendamentos_funcionario FOREIGN KEY (id_funcionario) REFERENCES funcionarios (id_funcionario)
        ON UPDATE CASCADE ON DELETE SET NULL
) ENGINE=InnoDB;

-- Usuários do sistema (login). Precisa existir antes do primeiro login.
-- A senha é gravada como SHA-256 em hexadecimal minúsculo (nunca texto puro).
CREATE TABLE IF NOT EXISTS usuarios (
    id_usuario BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
    usuario VARCHAR(50) NOT NULL,
    senha VARCHAR(255) NOT NULL,
    ativo TINYINT(1) NOT NULL DEFAULT 1,
    PRIMARY KEY (id_usuario),
    UNIQUE KEY uk_usuarios_usuario (usuario)
) ENGINE=InnoDB;
