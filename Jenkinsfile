pipeline {
    agent any

    environment {
        DOCKER_IMAGE = 'myregistry.com/erp-order-service'
        DOCKER_CREDENTIALS_ID = 'docker-hub-credentials'
        KUBECONFIG_CREDENTIALS_ID = 'k8s-config'
    }

    stages {
        stage('Checkout') {
            steps {
                checkout scm
            }
        }
        
        stage('Build & Test Backend') {
            steps {
                sh 'dotnet build ErpMicroservices.sln'
                sh 'dotnet test ErpMicroservices.sln --no-build'
            }
        }

        stage('Docker Build & Push') {
            steps {
                script {
                    docker.withRegistry('https://index.docker.io/v1/', "${DOCKER_CREDENTIALS_ID}") {
                        def img = docker.build("${DOCKER_IMAGE}:${env.BUILD_ID}", "-f OrderService.Api/Dockerfile .")
                        img.push()
                        img.push("latest")
                    }
                }
            }
        }

        stage('Deploy to Kubernetes') {
            steps {
                withKubeConfig([credentialsId: "${KUBECONFIG_CREDENTIALS_ID}"]) {
                    sh "sed -i 's|__IMAGE__|${DOCKER_IMAGE}:${env.BUILD_ID}|g' k8s/order-service-deployment.yaml"
                    sh 'kubectl apply -f k8s/order-service-deployment.yaml'
                    sh 'kubectl apply -f k8s/order-service-service.yaml'
                }
            }
        }
    }
}
