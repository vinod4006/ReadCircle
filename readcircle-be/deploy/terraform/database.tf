# Database resources

# DB Subnet Group
resource "aws_db_subnet_group" "db_subnet_group" {
  name       = "${var.app_name}-db-subnet-group-${var.environment}"
  subnet_ids = [aws_subnet.private_subnet_1.id, aws_subnet.private_subnet_2.id]

  tags = {
    Name = "${var.app_name}-db-subnet-group-${var.environment}"
  }
}

# RDS PostgreSQL Instance (Free Tier eligible)
resource "aws_db_instance" "postgres" {
  identifier             = "${var.app_name}-db-${var.environment}"
  allocated_storage      = 20 # Free tier eligible
  storage_type           = "gp2"
  engine                 = "postgres"
  engine_version         = "15.14" # Updated to a version confirmed available in AWS RDS
  instance_class         = "db.t3.micro" # Free tier eligible
  username               = var.db_username
  password               = var.db_password
  db_name                = var.db_name
  parameter_group_name   = "default.postgres15"
  skip_final_snapshot    = true
  publicly_accessible    = false
  multi_az               = false
  db_subnet_group_name   = aws_db_subnet_group.db_subnet_group.name
  vpc_security_group_ids = [aws_security_group.rds_sg.id]

  tags = {
    Name = "${var.app_name}-db-${var.environment}"
  }
}