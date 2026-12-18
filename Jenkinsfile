pipeline {
  agent any
  options { disableConcurrentBuilds() }
  environment {
    NAMESPACE = 'scm-4238'
    VERSION   = '1.0.0'
    PATH = "/opt/homebrew/bin:/usr/local/bin:/usr/local/share/dotnet:/Applications/Docker.app/Contents/Resources/bin:${env.HOME}/.dotnet:${env.PATH}"
    DOTNET_CLI_TELEMETRY_OPTOUT = '1'
    DOTNET_NOLOGO = '1'
  }
  stages {
    stage('Checkout') {
      steps {
        checkout scm
        sh 'echo "Commit: $(git rev-parse --short HEAD)"; git log -1 --oneline'
      }
    }
    stage('Build') {
      steps { sh 'dotnet build SCM-4238.slnx' }
    }
    stage('Test') {
      steps { sh 'dotnet test SCM-4238.slnx' }
    }
    stage('Docker images') {
      steps {
        sh '''
          docker build -t scm-4238-servicea:${VERSION} -f ServiceA/Dockerfile ServiceA
          docker build -t scm-4238-serviceb:${VERSION} -f ServiceB/Dockerfile ServiceB
          docker images | grep scm-4238
        '''
      }
    }
    stage('Deploy') {
      steps {
        withCredentials([string(credentialsId: 'scm-4238-jwt-secret', variable: 'JWT_SECRET')]) {
          sh '''
            kubectl apply -f k8s/namespace.yaml
            kubectl create secret generic scm-4238-jwt --from-literal=JWT_SECRET="$JWT_SECRET" -n ${NAMESPACE} --dry-run=client -o yaml | kubectl apply -f -
            kubectl apply -f k8s/
            kubectl rollout restart deployment/servicea deployment/serviceb -n ${NAMESPACE}
          '''
        }
      }
    }
    stage('Verify') {
      steps {
        sh '''
          kubectl rollout status deployment/servicea -n ${NAMESPACE}
          kubectl rollout status deployment/serviceb -n ${NAMESPACE}
          kubectl get pods -n ${NAMESPACE}
        '''
      }
    }
  }
  post {
    success { echo 'Pipeline completed successfully' }
    failure { echo 'Pipeline FAILED - stopped at the failing stage' }
  }
}
