-- =====================================================
-- 1. Таблица Projects (Проекты)
-- =====================================================
CREATE TABLE Projects (
    ProjectID INT IDENTITY(1,1) PRIMARY KEY,
    ContractNumber NVARCHAR(50) NOT NULL,
    ProjectName NVARCHAR(200) NOT NULL,
    Customer NVARCHAR(200) NOT NULL,
    StartDate DATE NOT NULL,
    EndDate DATE,
    ResponsiblePerson NVARCHAR(100)
);

-- =====================================================
-- 2. Таблица Sites (Участки)
-- =====================================================
CREATE TABLE Sites (
    SiteID INT IDENTITY(1,1) PRIMARY KEY,
    ProjectID INT NOT NULL,
    SiteName NVARCHAR(200) NOT NULL,
    WorkType NVARCHAR(100),
    AreaKm2 DECIMAL(10,2),
    GeographicBounds NVARCHAR(500),
    
    CONSTRAINT FK_Sites_Projects FOREIGN KEY (ProjectID) 
        REFERENCES Projects(ProjectID) ON DELETE CASCADE
);

-- =====================================================
-- 3. Таблица Profiles (Профили)
-- =====================================================
CREATE TABLE Profiles (
    ProfileID INT IDENTITY(1,1) PRIMARY KEY,
    SiteID INT NOT NULL,
    ProfileNumber NVARCHAR(50) NOT NULL,
    ProfileType NVARCHAR(50) CHECK (ProfileType IN ('ground', 'borehole', 'marine')),
    Direction NVARCHAR(50),
    Description NVARCHAR(500),
    
    CONSTRAINT FK_Profiles_Sites FOREIGN KEY (SiteID) 
        REFERENCES Sites(SiteID) ON DELETE CASCADE
);

-- =====================================================
-- 4. Таблица Stations (Пикеты)
-- =====================================================
CREATE TABLE Stations (
    StationID INT IDENTITY(1,1) PRIMARY KEY,
    ProfileID INT NOT NULL,
    StationNumber NVARCHAR(50) NOT NULL,
    StationMeters DECIMAL(10,2),
    Latitude DECIMAL(9,6) NOT NULL,
    Longitude DECIMAL(9,6) NOT NULL,
    Elevation DECIMAL(10,2) NOT NULL,
    StationType NVARCHAR(50) CHECK (StationType IN ('main', 'control', 'reference')),
    MeasurementsCount_N INT DEFAULT 0,
    
    CONSTRAINT FK_Stations_Profiles FOREIGN KEY (ProfileID) 
        REFERENCES Profiles(ProfileID) ON DELETE CASCADE,
    
    CONSTRAINT CHK_Coordinates CHECK (
        Latitude BETWEEN -90 AND 90 AND 
        Longitude BETWEEN -180 AND 180 AND 
        Elevation >= 0
    )
);

-- =====================================================
-- 5. Таблица NPoints (N-точки)
-- =====================================================
CREATE TABLE NPoints (
    PointID INT IDENTITY(1,1) PRIMARY KEY,
    StartStationID INT NOT NULL,
    EndStationID INT NOT NULL,
    NNumber INT NOT NULL,
    DistanceFromStartM DECIMAL(10,2) NOT NULL,
    Latitude DECIMAL(9,6) NOT NULL,
    Longitude DECIMAL(9,6) NOT NULL,
    Elevation DECIMAL(10,2) NOT NULL,
    MeasurementsCount_N INT DEFAULT 0,
    
    CONSTRAINT FK_NPoints_Stations_Start FOREIGN KEY (StartStationID) 
        REFERENCES Stations(StationID),
    
    CONSTRAINT FK_NPoints_Stations_End FOREIGN KEY (EndStationID) 
        REFERENCES Stations(StationID),
    
    CONSTRAINT CHK_NPoints_Coordinates CHECK (
        Latitude BETWEEN -90 AND 90 AND 
        Longitude BETWEEN -180 AND 180 AND 
        Elevation >= 0
    ),
    
    CONSTRAINT CHK_NNumber CHECK (NNumber > 0),
    
    CONSTRAINT CHK_Distance CHECK (DistanceFromStartM >= 0)
);

-- =====================================================
-- 6. Таблица Users (Пользователи)
-- =====================================================
CREATE TABLE Users (
    UserID INT IDENTITY(1,1) PRIMARY KEY,
    Login NVARCHAR(50) NOT NULL UNIQUE,
    PasswordHash NVARCHAR(256) NOT NULL,
    Role NVARCHAR(50) CHECK (Role IN ('Admin', 'Geophysicist', 'SeniorGeophysicist', 'Viewer')),
    FullName NVARCHAR(200) NOT NULL,
    Position NVARCHAR(100)
);

-- =====================================================
-- 7. Таблица Equipment (Оборудование)
-- =====================================================
CREATE TABLE Equipment (
    EquipmentID INT IDENTITY(1,1) PRIMARY KEY,
    Type NVARCHAR(100) NOT NULL,
    Model NVARCHAR(100),
    SerialNumber NVARCHAR(100) NOT NULL UNIQUE,
    CalibrationFactor DECIMAL(10,6),
    LastCalibrationDate DATE
);

-- =====================================================
-- 8. Таблица Measurements (Измерения)
-- =====================================================
CREATE TABLE Measurements (
    MeasurementID INT IDENTITY(1,1) PRIMARY KEY,
    StationID INT NOT NULL,
    EquipmentID INT NOT NULL,
    OperatorID INT NOT NULL,
    MeasurementTime DATETIME2 NOT NULL,
    InstrumentReading DECIMAL(10,4) NOT NULL,
    Temperature DECIMAL(5,2),
    TiltX DECIMAL(8,4),
    TiltY DECIMAL(8,4),
    TripNumber NVARCHAR(50),
    
    CONSTRAINT FK_Measurements_Stations FOREIGN KEY (StationID) 
        REFERENCES Stations(StationID),
    
    CONSTRAINT FK_Measurements_Equipment FOREIGN KEY (EquipmentID) 
        REFERENCES Equipment(EquipmentID),
    
    CONSTRAINT FK_Measurements_Users FOREIGN KEY (OperatorID) 
        REFERENCES Users(UserID)
);

-- =====================================================
-- 9. Таблица ControlObservations (Контрольные наблюдения)
-- =====================================================
CREATE TABLE ControlObservations (
    ControlID INT IDENTITY(1,1) PRIMARY KEY,
    MeasurementID INT NOT NULL,           -- основное измерение
    RepeatedMeasurementID INT NOT NULL,   -- повторное измерение
    Discrepancy DECIMAL(10,4),
    
    CONSTRAINT FK_Control_Measurement_Main FOREIGN KEY (MeasurementID) 
        REFERENCES Measurements(MeasurementID),
    
    CONSTRAINT FK_Control_Measurement_Repeated FOREIGN KEY (RepeatedMeasurementID) 
        REFERENCES Measurements(MeasurementID),
    
    CONSTRAINT UQ_Control_Pair UNIQUE (MeasurementID, RepeatedMeasurementID),
    
    CONSTRAINT CHK_Different_Measurements CHECK (MeasurementID != RepeatedMeasurementID)
);

-- =====================================================
-- 10. Таблица SyntheticData (Синтетические данные)
-- =====================================================
CREATE TABLE SyntheticData (
    SyntheticID INT IDENTITY(1,1) PRIMARY KEY,
    StationID INT NOT NULL,
    AnomalyType NVARCHAR(100),
    SyntheticGValue DECIMAL(10,4) NOT NULL,
    NoiseLevel DECIMAL(10,4),
    
    CONSTRAINT FK_Synthetic_Stations FOREIGN KEY (StationID) 
        REFERENCES Stations(StationID) ON DELETE CASCADE
);

-- =====================================================
-- 11. Таблица CalculatedResults (Результаты расчетов)
-- =====================================================
CREATE TABLE CalculatedResults (
    ResultID INT IDENTITY(1,1) PRIMARY KEY,
    MeasurementID INT NOT NULL UNIQUE,
    NormalG DECIMAL(10,4),
    FreeAirReduction DECIMAL(10,4),
    BouguerReduction DECIMAL(10,4),
    BouguerAnomaly DECIMAL(10,4),
    
    CONSTRAINT FK_Results_Measurements FOREIGN KEY (MeasurementID) 
        REFERENCES Measurements(MeasurementID) ON DELETE CASCADE
);

-- =====================================================
-- Индексы для ускорения поиска
-- =====================================================

-- Индексы по внешним ключам
CREATE INDEX IX_Sites_ProjectID ON Sites(ProjectID);
CREATE INDEX IX_Profiles_SiteID ON Profiles(SiteID);
CREATE INDEX IX_Stations_ProfileID ON Stations(ProfileID);
CREATE INDEX IX_NPoints_StartStationID ON NPoints(StartStationID);
CREATE INDEX IX_NPoints_EndStationID ON NPoints(EndStationID);
CREATE INDEX IX_Measurements_StationID ON Measurements(StationID);
CREATE INDEX IX_Measurements_EquipmentID ON Measurements(EquipmentID);
CREATE INDEX IX_Measurements_OperatorID ON Measurements(OperatorID);
CREATE INDEX IX_Control_MeasurementID ON ControlObservations(MeasurementID);
CREATE INDEX IX_Control_RepeatedID ON ControlObservations(RepeatedMeasurementID);
CREATE INDEX IX_Synthetic_StationID ON SyntheticData(StationID);

-- Индексы для поиска по датам и номерам
CREATE INDEX IX_Measurements_Time ON Measurements(MeasurementTime);
CREATE INDEX IX_Measurements_TripNumber ON Measurements(TripNumber);
CREATE INDEX IX_Projects_ContractNumber ON Projects(ContractNumber);
