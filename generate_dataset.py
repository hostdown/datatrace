import csv
import random
from datetime import datetime, timedelta
import math

# Configuración de simulación
num_records = 50000  # 50k filas para probar rendimiento
start_time = datetime(2026, 10, 1, 0, 0, 0)

cluster_nodes = [f"node-aws-euwest1-{i:02d}" for i in range(1, 11)]
container_images = [
    "redis:7-alpine", "nginx:latest", "postgres:15-alpine", 
    "node-api:v2.1", "python-worker:v1.0", "java-billing-service:v3.0"
]
namespaces = ["production", "staging", "ingress", "monitoring"]
status_list = ["Finished", "Finished", "Finished", "Failed_OOM", "Failed_Timeout", "Evicted"]

filename = "cluster_telemetry_dataset.csv"
print(f"Generando {num_records} registros en '{filename}'...")

with open(filename, mode='w', newline='', encoding='utf-8') as file:
    writer = csv.writer(file)
    
    # Escribir cabecera
    writer.writerow([
        "TaskID", "ClusterNode", "Namespace", "ContainerImage", 
        "Timestamp", "ExecutionTimeSeconds", "CPULimitvCPU", 
        "CPUUsagePct", "RAMLimitMB", "RAMUsageMB", "RAMUsagePct", 
        "Status", "ExitCode"
    ])

    for i in range(1, num_records + 1):
        timestamp = start_time + timedelta(seconds=random.randint(1, 86400 * 7))
        
        # Duración con distribución exponencial (equivalente a scale=120)
        duration = round(random.expovariate(1.0 / 120.0) + 0.5, 2)
        
        cpu_limit = random.choice([0.5, 1.0, 2.0, 4.0])
        
        # Simulación de distribución normal para CPU (media 45, desviación 25)
        cpu_usage_pct = round(min(100.0, max(1.0, random.gauss(45, 25))), 2)

        ram_limit_mb = random.choice([512, 1024, 2048, 4096, 8192])
        
        # Simulación de distribución normal para RAM (media 60, desviación 20)
        ram_usage_pct = round(min(100.0, max(1.0, random.gauss(60, 20))), 2)
        ram_usage_mb = round((ram_usage_pct / 100.0) * ram_limit_mb, 2)
        
        # Si la RAM pasa del 95%, forzar un fallo OOM
        if ram_usage_pct > 95.0:
            status = "Failed_OOM"
        else:
            status = random.choices(status_list, weights=[70, 10, 10, 4, 4, 2])[0]
            
        exit_code = 137 if status == "Failed_OOM" else (0 if status == "Finished" else random.choice([1, 143, 255]))

        writer.writerow([
            f"task-{i:06d}",
            random.choice(cluster_nodes),
            random.choice(namespaces),
            random.choice(container_images),
            timestamp.strftime("%Y-%m-%d %H:%M:%S"),
            duration,
            cpu_limit,
            cpu_usage_pct,
            ram_limit_mb,
            ram_usage_mb,
            ram_usage_pct,
            status,
            exit_code
        ])

print(f"¡Dataset generado con éxito: {filename}!")